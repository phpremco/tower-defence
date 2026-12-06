using System;
using System.Collections.Generic;
using Game.Platform;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Shows a moment of the level the player must not miss (a boss that comes up once, a span that falls): the whole
    /// game is held, as under a story box, the camera glides there, the moment plays on unscaled time, and the camera
    /// glides back to exactly the view the player had. No defence and no building time is lost: nothing that runs on
    /// the game's clock moves, and the game goes on at the player's own speed. Cancel skips it (Esc, the right mouse
    /// button or B, and the button on the screen); confirm does not, because a player who is building would skip it by
    /// accident. A pause (the menu, a lost window or gamepad) freezes it where it is. One moment at a time, in the
    /// order asked for, and only while the field is live: never over a conversation or a boss's meeting.
    /// </summary>
    /// <remarks>
    /// S5 P2: a told moment (<see cref="FocusMoment.Told"/>) follows its target, shows until it is told to leave and keeps
    /// the hold until it is told it is over, so whoever asked can give the game back in the very frame its act ends. Any
    /// button skips it after its guard; a skipped told moment also keeps its hold until it is over.
    /// Its LateUpdate comes before the story listener's, so the moment is shown before what is said about it, and the
    /// conversation that follows takes its hold in the frame this one is given back.
    /// </remarks>
    [DefaultExecutionOrder(-50)]
    public sealed class FocusDirector : MonoBehaviour
    {
        /// <summary>Seconds of the camera's glide there and back (S5 P2: a told moment's owner starts it home this early).</summary>
        public const float GlideSeconds = 0.85f;
        private const float SkipGlideSeconds = 0.3f;

        // The moment is watched a little closer than the level is played, never from further away than the player is.
        private const float FocusZoom = 1.2f;

        // A hitch (the first use of a model) must not swallow half of a moment of a few seconds.
        private const float LongestStep = 0.1f;

        // Input events arrive before Update, so the press that closes the pause menu would also skip the moment.
        private const int PauseGraceFrames = 1;

        private readonly Queue<FocusMoment> _waiting = new Queue<FocusMoment>();
        // Moments of something that happens in this very frame: before the others, and the game may not run on first.
        private readonly Queue<FocusMoment> _urgent = new Queue<FocusMoment>();
        private readonly FocusTimeline _timeline = new FocusTimeline(GlideSeconds, SkipGlideSeconds);
        private LevelContext _context;
        private CameraPanZoom _pan;
        private TimeController _time;
        private IInputProvider _input;
        private FocusMoment _moment;
        private CameraPanZoom.ViewState _home;
        private Vector3 _there;
        private Vector3 _leftFrom;
        private float _thereZoom;
        private float _leftFromZoom;
        private bool _leavingOverview;
        private int _lastPausedFrame = -PauseGraceFrames - 1;
        private float _momentAge;
        private bool _skipped;

        /// <summary>Only added to a level that shows moments: bots, tools and tests have none, and what would ask plays on by itself.</summary>
        public void Initialize(LevelContext context, CameraPanZoom pan, TimeController time, IInputProvider input)
        {
            _context = context;
            _pan = pan;
            _time = time;
            _input = input;
            context.Focus = this;
            _input.Cancelled += OnCancelled;
        }

        /// <summary>True from the moment the game is held until it is given back.</summary>
        public bool IsActive => _moment != null;

        /// <summary>The stage of the moment under way, for views and probes.</summary>
        public FocusTimeline.Stage Stage => _timeline.Current;

        /// <summary>The seconds of this frame on the moment's own clock: zero while the game is paused.</summary>
        public float DeltaTime => _context.Paused ? 0f : Mathf.Min(Time.unscaledDeltaTime, LongestStep);

        /// <summary>How many moments were shown or skipped in this level, for probes.</summary>
        public int Count { get; private set; }

        /// <summary>Raised when a moment takes the screen (true) and when it gives it back (false).</summary>
        public event Action<bool> ActiveChanged;

        /// <summary>Asks for a moment; it plays as soon as the field is live.</summary>
        public void Show(FocusMoment moment)
        {
            if (_context.Outcome == LevelOutcome.Running)
            {
                _waiting.Enqueue(moment);
            }
        }

        /// <summary>
        /// Asks for a moment of something that happens in this very frame (a boss that starts to come up). The game is
        /// held from the end of this frame on, also under a conversation that is only queued or a slow-motion beat; when
        /// something else already holds it, the moment waits under its own hold too, so no live frame passes between.
        /// </summary>
        public void ShowNow(FocusMoment moment)
        {
            if (_context.Outcome == LevelOutcome.Running)
            {
                _urgent.Enqueue(moment);
            }
            else
            {
                moment.Dropped?.Invoke();
            }
        }

        /// <summary>Cuts the moment short: the camera goes straight back. Not within the moment's guard.</summary>
        public void Skip()
        {
            if (_moment != null && !_context.Paused && _momentAge >= _moment.SkipGuardSeconds)
            {
                CutShort();
            }
        }

        /// <summary>Any button was pressed: a moment that asks for it is skipped (after its guard).</summary>
        public void SkipByButton()
        {
            if (_moment != null && _moment.AnyButtonSkips)
            {
                Skip();
            }
        }

        /// <summary>True when the moment under way was skipped (or cut short because what it shows is gone).</summary>
        public bool WasSkipped(FocusMoment moment) => _moment == moment && _skipped;

        /// <summary>True while the moment under way may be skipped by any button.</summary>
        public bool AnyButtonSkips => _moment != null && _moment.AnyButtonSkips;

        /// <summary>A told moment's camera starts home now, at the normal pace; the game stays held.</summary>
        public void Leave(FocusMoment moment)
        {
            if (_moment == moment && _timeline.Leave())
            {
                _leftFrom = _pan.Focus;
                _leftFromZoom = _pan.Zoom;
            }
        }

        /// <summary>A told moment is over: it ends in this frame's LateUpdate and the game is given back there.</summary>
        public void Over(FocusMoment moment)
        {
            if (_moment == moment)
            {
                _timeline.Over();
            }
        }

        private void CutShort()
        {
            if (_leavingOverview)
            {
                // The camera has not left yet: the skip is taken from the view it stands in.
                _leavingOverview = false;
                Depart();
            }

            if (_timeline.Skip())
            {
                _skipped = true;
                _leftFrom = _pan.Focus;
                _leftFromZoom = _pan.Zoom;
            }
        }

        private void OnCancelled()
        {
            if (Time.frameCount - _lastPausedFrame > PauseGraceFrames)
            {
                Skip();
            }
        }

        private bool FieldIsLive => _context.Outcome == LevelOutcome.Running && !_context.InputBlocked && !_context.StoryBusy
            && !_context.BriefingPending && !_context.ReconPending && !_time.IsSlowed;

        // Only another owner's hold (or the player's pause) may keep an urgent moment waiting. Never a queued conversation
        // or a slow-motion beat: those wait for, or end on, the hold this moment has already taken.
        private bool MayInterrupt => !_context.Paused && !_context.BriefingPending && !_context.ReconPending && !_time.IsHeldByOther(this);

        // Late, so the hold is taken and given back when every press of the frame has been handled: the press that skips
        // never also cancels or places what the player was building.
        private void LateUpdate()
        {
            if (_context == null)
            {
                return;
            }

            // Before the pause: a pause in the frame a boss starts to rise must not let the rise run on unseen after it.
            HoldForUrgent();
            if (_context.Paused)
            {
                _lastPausedFrame = Time.frameCount;
                return;
            }

            if (_moment != null)
            {
                Advance();
            }
            else if (_urgent.Count > 0)
            {
                if (MayInterrupt)
                {
                    Begin(_urgent.Dequeue());
                }
            }
            else if (_waiting.Count > 0 && FieldIsLive)
            {
                Begin(_waiting.Dequeue());
            }
        }

        private void HoldForUrgent()
        {
            if (_moment != null || _urgent.Count == 0)
            {
                return;
            }

            DropGone();
            if (_urgent.Count == 0)
            {
                EndActive();
            }
            else if (!_context.BriefingPending && !_context.ReconPending)
            {
                _time.Hold(this);
            }
        }

        private void DropGone()
        {
            while (_urgent.Count > 0 && (_context.Outcome != LevelOutcome.Running || !IsValid(_urgent.Peek())))
            {
                _urgent.Dequeue().Dropped?.Invoke();
            }
        }

        private static bool IsValid(FocusMoment moment) => moment.StillValid == null || moment.StillValid();

        private void Begin(FocusMoment moment)
        {
            _moment = moment;
            _momentAge = 0f;
            _skipped = false;
            Count++;
            _time.Hold(this);
            // Still on when it follows another urgent moment: the HUD never shows between the two.
            if (!_context.FocusActive)
            {
                _context.FocusActive = true;
                ActiveChanged?.Invoke(true);
            }

            // Under the hold an overview the player was in eases back by itself; the view to return to is the one after it.
            _leavingOverview = _pan.InOverview;
            if (!_leavingOverview)
            {
                Depart();
            }
        }

        private void Depart()
        {
            _home = _pan.Capture();
            _pan.Locked = true;
            _pan.MayLeaveField = true;
            _there = new Vector3(_moment.At.x, 0f, _moment.At.z);
            _thereZoom = Mathf.Max(_home.Zoom, _pan.PlayZoom * FocusZoom);
            if (_moment.IsTold)
            {
                _timeline.BeginTold(_moment.Seconds);
            }
            else
            {
                _timeline.Begin(_moment.Seconds);
            }
        }

        // Where the camera keeps to now: the moving target of a told moment, else the fixed place.
        private Vector3 There()
        {
            if (_moment.Follow == null)
            {
                return _there;
            }

            Vector3 at = _moment.Follow();
            return new Vector3(at.x, 0f, at.z);
        }

        // A told moment that is gone (its boss died) or was never told to end does not keep the game: the guard.
        private bool ToldOverByItself()
        {
            if (!_moment.IsTold)
            {
                return false;
            }

            if (_timeline.Current == FocusTimeline.Stage.Home && !IsValid(_moment))
            {
                return true;
            }

            if (_momentAge > _moment.Seconds + 2f * GlideSeconds + LongestStep)
            {
                Debug.LogWarning("[Focus] a told moment was never told to end; its longest time ended it.");
                return true;
            }

            return false;
        }

        private void Advance()
        {
            // What it shows is gone (a boss that died, the level that ended): the camera goes back at once.
            if (!IsValid(_moment))
            {
                CutShort();
            }

            if (_leavingOverview)
            {
                if (!_pan.InOverview)
                {
                    _leavingOverview = false;
                    Depart();
                }

                return;
            }

            _momentAge += DeltaTime;
            if (ToldOverByItself())
            {
                _timeline.Over();
            }

            bool entered = _timeline.Tick(DeltaTime);
            switch (_timeline.Current)
            {
                case FocusTimeline.Stage.GlidingThere:
                    Glide(_home.Focus, _home.Zoom, There(), _thereZoom);
                    break;
                case FocusTimeline.Stage.Showing:
                    if (entered || _moment.Follow != null)
                    {
                        _pan.SetView(There(), _thereZoom);
                        _leftFrom = _pan.Focus;
                        _leftFromZoom = _pan.Zoom;
                    }

                    if (entered)
                    {
                        _moment.Started?.Invoke();
                    }

                    break;
                case FocusTimeline.Stage.GlidingBack:
                    Glide(_leftFrom, _leftFromZoom, _home.Focus, _home.Zoom);
                    break;
                case FocusTimeline.Stage.Home:
                    break;
                default:
                    Finish();
                    break;
            }
        }

        // The zoom runs on a log scale, so the approach feels even from start to finish (as the recon's).
        private void Glide(Vector3 from, float fromZoom, Vector3 to, float toZoom)
        {
            float t = Mathf.SmoothStep(0f, 1f, _timeline.Share);
            _pan.SetView(Vector3.Lerp(from, to, t), Mathf.Exp(Mathf.Lerp(Mathf.Log(fromZoom), Mathf.Log(toZoom), t)));
        }

        private void Finish()
        {
            FocusMoment moment = _moment;
            _pan.Restore(_home);
            _pan.Locked = false;
            _pan.MayLeaveField = false;
            // Told while the game is still held: what it starts (a conversation) is queued before anything moves.
            moment.Finished?.Invoke();
            _moment = null;
            DropGone();
            // With another urgent moment waiting the hold stays and the HUD stays away: that one begins as soon as it
            // may, or HoldForUrgent lets go.
            if (_urgent.Count == 0)
            {
                EndActive();
            }
        }

        private void EndActive()
        {
            if (_context.FocusActive)
            {
                _context.FocusActive = false;
                ActiveChanged?.Invoke(false);
            }

            _time.Release(this);
        }

        // The level is being left: the camera and the clock go with it (the time controller resets the clock).
        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.Cancelled -= OnCancelled;
            }
        }
    }
}
