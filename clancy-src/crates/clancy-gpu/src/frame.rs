//! Frame pacing: the title sets a frame interval and waits for each frame
//! to begin. Ours is a clock started by the first interval set, ticking
//! once per interval; the token is the frame number. Each event kind
//! (origin, vblank, flip) happens once per tick, so two waits for the same
//! kind never end on the same tick: the title polls the origin
//! with "token on time-out" (starting its next frame at once) and is paced
//! by a blocking wait for the flip before each present.
//!
//! shortcut: event offsets are ignored (every event is at the tick); tie
//! the clock to presentation if a title paces by them.
#![allow(clippy::not_unsafe_ptr_arg_deref)]

use std::sync::Mutex;
use std::sync::atomic::{AtomicU32, AtomicU64, Ordering};
use std::time::{Duration, Instant};

use crate::object::{HRESULT, S_FALSE, S_OK, This};

/// What a wait returns when its time is up first.
const TIMEOUT: HRESULT = S_FALSE;
/// The frame-origin event: the one that starts frames and makes tokens.
const ORIGIN: u32 = 0;
/// Make the frame's token even if the wait times out (the title starts the
/// frame early).
const TOKEN_ON_TIMEOUT: u32 = 2;
const SIXTIETH: Duration = Duration::from_micros(16_667);
/// How long before a frame deadline a sleep stops sleeping and spins (ported
/// from PengVIn's `pengvin-vk/src/pacing.rs` `SPIN_TAIL_NS`).
const SPIN_TAIL: Duration = Duration::from_micros(150);

/// Hybrid waitable-timer sleep + short spin-tail (`CLANCY_PRECISE_SLEEP=0`
/// restores plain OS sleep): Windows' scheduler wakes ordinary sleeps up to
/// milliseconds late, so we sleep on a reusable high-resolution waitable timer
/// (when available) and spin the final 150 us to keep frame pacing steady.
fn precise_sleep() -> bool {
    static ON: std::sync::OnceLock<bool> = std::sync::OnceLock::new();
    *ON.get_or_init(|| {
        let on = !matches!(
            std::env::var("CLANCY_PRECISE_SLEEP").as_deref().map(str::trim),
            Ok("0" | "off" | "false" | "no")
        );
        if on {
            let high_res_timer = high_res_timer_available();
            tracing::info!(
                spin_tail_us = SPIN_TAIL.as_micros() as u64,
                high_res_timer,
                "frame pacing: hybrid sleep + spin-tail enabled (CLANCY_PRECISE_SLEEP=0 to disable)"
            );
        }
        on
    })
}

/// Converts a positive sleep duration to the negative 100-ns relative due time
/// expected by `SetWaitableTimer`. Returns `None` for durations under 100 ns.
fn due_time_100ns(duration: Duration) -> Option<i64> {
    let ticks = duration.as_nanos() / 100;
    if ticks == 0 {
        return None;
    }
    let clamped = ticks.min(i64::MAX as u128) as i64;
    Some(-clamped)
}

#[cfg(windows)]
mod waitable {
    use std::cell::RefCell;
    use std::time::Duration;

    use windows_sys::Win32::Foundation::{CloseHandle, HANDLE, WAIT_OBJECT_0};
    use windows_sys::Win32::System::Threading::{
        CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, CreateWaitableTimerExW, INFINITE, SetWaitableTimer,
        TIMER_ALL_ACCESS, WaitForSingleObject,
    };

    struct Timer(HANDLE);

    impl Timer {
        fn new() -> Option<Self> {
            // SAFETY: null security attributes and name create a private anonymous timer.
            let handle = unsafe {
                CreateWaitableTimerExW(
                    std::ptr::null(),
                    std::ptr::null(),
                    CREATE_WAITABLE_TIMER_HIGH_RESOLUTION,
                    TIMER_ALL_ACCESS,
                )
            };
            (!handle.is_null()).then_some(Self(handle))
        }

        fn sleep(&self, duration: Duration) -> bool {
            let Some(due_time) = super::due_time_100ns(duration) else {
                return true;
            };
            // SAFETY: `self.0` is a live waitable timer handle owned by this thread-local,
            // and `due_time` points to a valid stack `i64` for the duration of the call.
            let ok = unsafe {
                SetWaitableTimer(self.0, &due_time, 0, None, std::ptr::null(), 0) != 0
            };
            if !ok {
                return false;
            }
            // SAFETY: `self.0` is a valid waitable timer handle with a one-shot due time set.
            unsafe { WaitForSingleObject(self.0, INFINITE) == WAIT_OBJECT_0 }
        }
    }

    impl Drop for Timer {
        fn drop(&mut self) {
            // SAFETY: `self.0` is uniquely owned by `Timer` and non-null.
            unsafe {
                CloseHandle(self.0);
            }
        }
    }

    thread_local! {
        static THREAD_TIMER: RefCell<Option<Option<Timer>>> = const { RefCell::new(None) };
    }

    pub(super) fn available() -> bool {
        THREAD_TIMER.with(|cell| {
            let mut slot = cell.borrow_mut();
            let timer = slot.get_or_insert_with(Timer::new);
            timer.is_some()
        })
    }

    pub(super) fn sleep(duration: Duration) -> bool {
        THREAD_TIMER.with(|cell| {
            let mut slot = cell.borrow_mut();
            let timer = slot.get_or_insert_with(Timer::new);
            timer.as_ref().is_some_and(|t| t.sleep(duration))
        })
    }
}

#[cfg(not(windows))]
mod waitable {
    use std::time::Duration;

    pub(super) fn available() -> bool {
        false
    }

    pub(super) fn sleep(_duration: Duration) -> bool {
        false
    }
}

fn high_res_timer_available() -> bool {
    waitable::available()
}

fn sleep_for(duration: Duration) {
    if duration.is_zero() {
        return;
    }
    if !precise_sleep() {
        std::thread::sleep(duration);
        return;
    }
    let deadline = Instant::now() + duration;
    if let Some(bulk) = duration.checked_sub(SPIN_TAIL)
        && !bulk.is_zero()
        && !waitable::sleep(bulk)
    {
        std::thread::sleep(bulk);
    }
    while Instant::now() < deadline {
        std::hint::spin_loop();
    }
}

struct Clock {
    start: Instant,
    interval: Duration,
    /// The tick number at `start` (ticks go on across interval changes).
    first: u64,
}

static CLOCK: Mutex<Option<Clock>> = Mutex::new(None);
static FRAME: AtomicU64 = AtomicU64::new(0);
/// When the last frame began, for even pacing ([`even_pacing`]).
static LAST_BEGIN: Mutex<Option<Instant>> = Mutex::new(None);

/// Even pacing: frames begin at least one interval apart, never sooner to catch up (see
/// [`wait`]). (Zelbrad/VIda-CLANCY 6426a77.) `CLANCY_EVEN_PACING=1` always, `0` never; unset,
/// while AMD's frame generation generates: measured there (1.7.1, RX 7800 XT, 1440p, the title
/// at 27 fps under a cap of 60) the longest steps between shown pictures 22 % shorter and the
/// slowest 1 % of the title's frames about 60 % faster, no cost in fps; with Intel's
/// frame generation, which paces its own pictures, no gain.
fn even_pacing() -> bool {
    #[derive(Clone, Copy, PartialEq)]
    enum Mode {
        Always,
        Never,
        WithFsr,
    }
    static MODE: std::sync::OnceLock<Mode> = std::sync::OnceLock::new();
    let mode = *MODE.get_or_init(|| match std::env::var("CLANCY_EVEN_PACING").as_deref().map(str::trim) {
        Ok("1") => {
            tracing::info!("frame pacing: even (a frame begins at least one interval after the last, never sooner to catch up)");
            Mode::Always
        }
        Ok("0") => Mode::Never,
        _ => {
            tracing::info!("frame pacing: even while AMD's frame generation generates (CLANCY_EVEN_PACING=1 always, 0 never)");
            Mode::WithFsr
        }
    });
    match mode {
        Mode::Always => true,
        Mode::Never => false,
        Mode::WithFsr => crate::dlssfg::fsr_generating(),
    }
}

fn clock() -> std::sync::MutexGuard<'static, Option<Clock>> {
    CLOCK.lock().unwrap_or_else(|e| e.into_inner())
}

/// Device method: a frame every `length` microseconds. The period is how
/// many intervals a frame may take to reach the display (pipeline depth),
/// not part of the rate.
pub(crate) extern "system" fn set_interval(
    _: This,
    _output: This,
    length: u32,
    _period: u32,
    _flags: u32,
) -> HRESULT {
    let interval = match length {
        0 => SIXTIETH,
        us => Duration::from_micros(u64::from(us)),
    };
    REQUESTED_US.store(u64::try_from(interval.as_micros()).unwrap_or(u64::MAX), Ordering::Relaxed);
    let selected = selected_interval(interval);
    tracing::info!(?interval, ?selected, "frame interval: requested and selected");
    start_clock(selected);
    S_OK
}

/// The interval the title last asked for, in microseconds (0: none yet).
static REQUESTED_US: AtomicU64 = AtomicU64::new(0);
/// The frame-rate cap of the title's settings as last applied (the F10
/// menu's or `settings.ini`'s `frame_rate`), 0 before any.
static SETTING_RATE: AtomicU32 = AtomicU32::new(0);

/// A cap other than the title's own 30 or 60 frames a second (40, 120, 240),
/// if one is asked for: `CLANCY_FRAME_RATE` when set (it fixes the setting),
/// else the settings' `frame_rate`.
fn override_rate() -> Option<u32> {
    std::env::var("CLANCY_FRAME_RATE")
        .ok()
        .and_then(|rate| rate.trim().parse::<u32>().ok())
        .or_else(|| Some(SETTING_RATE.load(Ordering::Relaxed)))
        .filter(|rate| (31..=1000).contains(rate))
}

/// The clock's interval for a requested one. The title still requests a
/// 60 Hz device clock with a 40, 120 or 240 setting; requests for longer intervals,
/// such as a 30 Hz sequence, are kept.
fn selected_interval(interval: Duration) -> Duration {
    override_rate()
        .filter(|_| interval <= SIXTIETH)
        .map_or(interval, |rate| Duration::from_secs(1) / rate)
}

/// The clock runs at `interval` from now, after the last tick handed out.
fn start_clock(interval: Duration) {
    let first = LAST.iter().map(|t| t.load(Ordering::Relaxed)).max().unwrap_or(0);
    *clock() = Some(Clock { start: Instant::now(), interval, first });
}

/// The title's settings applied a frame-rate cap of `rate` frames a second
/// (`frame_rate`, field 0x660). The title keeps asking for a 60 Hz device
/// clock whatever its cap, so a cap of 120 or 240 takes effect here: the
/// clock is set again from the interval the title asked for.
pub fn setting_rate(rate: u32) {
    if SETTING_RATE.swap(rate, Ordering::Relaxed) == rate {
        return;
    }
    let requested = REQUESTED_US.load(Ordering::Relaxed);
    if requested == 0 {
        return; // set_interval has not run yet; it reads the rate then.
    }
    let interval = Duration::from_micros(requested);
    let selected = selected_interval(interval);
    if clock_interval() != selected {
        tracing::info!(rate, ?interval, ?selected, "frame interval: the settings' frame-rate cap changed");
        start_clock(selected);
    }
}

/// The clock's interval now (a sixtieth before the title set one).
fn clock_interval() -> Duration {
    clock().as_ref().map_or(SIXTIETH, |c| c.interval)
}

/// Device method: events are scheduled at every tick.
pub(crate) extern "system" fn schedule(
    _: This,
    _kind: u32,
    _offset: u32,
    _list: *const u8,
    _flags: u32,
) -> HRESULT {
    S_OK
}

/// Frames begun so far (frame waits that ended).
pub fn current() -> u64 {
    FRAME.load(Ordering::Relaxed)
}

/// Per event kind (origin, vblank, flip and later kinds): the last tick a
/// wait for it ended on.
static LAST: [AtomicU64; 3] = [const { AtomicU64::new(0) }; 3];

fn last(kind: u32) -> &'static AtomicU64 {
    &LAST[(kind as usize).min(LAST.len() - 1)]
}

/// The next tick after now and after the last one a wait for `kind` ended
/// on (an event happens once per tick: a wait woken a little early must not
/// let the next one end on the same tick), and how long until it.
fn next_tick(kind: u32) -> (u64, Duration, Duration) {
    let mut clock = clock();
    let c = clock.get_or_insert_with(|| Clock {
        start: Instant::now(),
        interval: SIXTIETH,
        first: 0,
    });
    let elapsed = c.start.elapsed().as_nanos();
    let interval = c.interval;
    let interval_ns = interval.as_nanos().max(1);
    let tick =
        (c.first + (elapsed / interval_ns + 1) as u64).max(last(kind).load(Ordering::Relaxed) + 1);
    let at = u128::from(tick - c.first) * interval_ns;
    (
        tick,
        Duration::from_nanos(at.saturating_sub(elapsed) as u64),
        interval,
    )
}
/// Device method: blocks until the next tick (or the time-out); an origin
/// wait then hands out the new frame's token. Other events keep the token
/// the title passes. Ticks are absolute (start plus whole intervals), so
/// lateness never accumulates.
pub(crate) extern "system" fn wait(
    _: This,
    kind: u32,
    timeout_ms: u32,
    _list: *const u8,
    flags: u32,
    token: *mut u64,
) -> HRESULT {
    clancy_tracy::title_thread_name("title: waits for frame events");
    let _zones = crate::submitzones::enter(crate::submitzones::Place::FrameWait);
    let origin = kind == ORIGIN;
    let (mut tick, mut wait, interval) = next_tick(kind);
    let limit = Duration::from_millis(u64::from(timeout_ms));
    // A poll: its time is up before the clock's next tick can come.
    let _timed = crate::framewaits::call(if limit < interval {
        crate::framewaits::Call::EventPoll
    } else {
        crate::framewaits::Call::EventWait
    });
    // A blocking wait for an event that has happened since the last wait
    // for it ended (a frame took longer than a tick) ends at once, on the
    // tick that passed: sleeping on to the next one cost 17 ms of every
    // 730 ms frame (one run: "2.0 frame waits sleeping 16.8 ms"). Polls (a
    // time-out shorter than a tick) answer as before.
    let even = origin && even_pacing() && limit >= clock_interval();
    if even {
        // Even pacing (`CLANCY_EVEN_PACING=1`): a frame begins one interval after the last one
        // began, or at once if it is late, but never sooner. On the grid a late frame is
        // followed by one begun at once to catch up (presents 14 ms apart after 45 ms ones at a
        // 33 ms cap), which frame generation shows as a judder.
        let begun = *LAST_BEGIN.lock().unwrap_or_else(|e| e.into_inner());
        let now = Instant::now();
        wait = begun.map_or(Duration::ZERO, |b| (b + clock_interval()).saturating_duration_since(now));
    } else if limit >= wait
        && tick > last(kind).load(Ordering::Relaxed) + 1
    {
        tick -= 1;
        wait = Duration::ZERO;
    }
    crate::framewaits::slept(wait.min(limit).as_micros() as u64);
    let hr = if wait > limit {
        sleep_for(limit);
        TIMEOUT
    } else {
        sleep_for(wait);
        last(kind).fetch_max(tick, Ordering::Relaxed);
        if even {
            // The begin kept on the even schedule when on time (the sleep's few hundred
            // microseconds over do not add up), moved to now when late.
            let now = Instant::now();
            let mut begun = LAST_BEGIN.lock().unwrap_or_else(|e| e.into_inner());
            let target = begun.map_or(now, |b| b + clock_interval());
            *begun = Some(if now.saturating_duration_since(target) < Duration::from_millis(2) { target } else { now });
        }
        S_OK
    };
    #[cfg(feature = "diagnostics")]
    {
        use crate::copystat::{C, add};
        add(C::PaceWaits, 1);
        add(C::PaceUs, wait.min(limit).as_micros() as u64);
    }
    // A frame begun on a time-out takes no tick: its flip still does.
    if origin && (hr == S_OK || flags & TOKEN_ON_TIMEOUT != 0) {
        // Tokens count frames (consecutive), not ticks.
        let frame = FRAME.fetch_add(1, Ordering::Relaxed) + 1;
        // The title's frame as it begins one: the origin event's new token.
        clancy_tracy::frame_mark_named!("title frame (origin event)");
        crate::host::tick();
        crate::cardmem::pressure_tick(frame);
        crate::stall::start();
        crate::reflex::submit_begin();
        if !token.is_null() {
            // SAFETY: checked non-null; the title passes its token.
            unsafe { token.write(frame) };
        }
    }
    #[cfg(feature = "diagnostics")]
    tracing::trace!(
        kind,
        timeout_ms,
        flags,
        hr,
        tick,
        wait_us = wait.as_micros() as u64,
        frame = current(),
        "frame wait: returned"
    );
    hr
}

/// Device method: no statistics are kept, so none are returned.
pub(crate) extern "system" fn statistics(
    _: This,
    _token: u64,
    _kinds: u32,
    count: *mut u32,
    _out: *mut u8,
) -> HRESULT {
    if !count.is_null() {
        // SAFETY: checked non-null.
        unsafe { count.write(0) };
    }
    S_OK
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn due_time_100ns_converts_positive_durations_negatively() {
        assert_eq!(due_time_100ns(Duration::ZERO), None);
        assert_eq!(due_time_100ns(Duration::from_nanos(99)), None);
        assert_eq!(due_time_100ns(Duration::from_nanos(100)), Some(-1));
        assert_eq!(due_time_100ns(Duration::from_micros(250)), Some(-2_500));
        assert_eq!(due_time_100ns(Duration::from_millis(16)), Some(-160_000));
    }

    #[test]
    fn sleep_for_handles_zero_and_short_waits() {
        sleep_for(Duration::ZERO);
        let start = Instant::now();
        sleep_for(Duration::from_millis(2));
        assert!(start.elapsed() >= Duration::from_micros(1_500));
    }

    #[cfg(windows)]
    #[test]
    fn high_res_waitable_timer_is_usable_on_windows() {
        assert!(high_res_timer_available());
        assert!(waitable::sleep(Duration::from_millis(1)));
    }
}
