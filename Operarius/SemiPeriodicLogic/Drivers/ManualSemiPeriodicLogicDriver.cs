using System;

namespace Operarius
{
    public class ManualSemiPeriodicLogicDriver : PeriodicLikeLogicManualDriver<ISemiPeriodicLogicDriverCtl>, ISemiPeriodicLogicDriverCtl, ITickRescheduleSource
    {
        internal event Action? ImmediateTickRequested;

        public ManualSemiPeriodicLogicDriver()
        {
            var time = DateTime.MinValue.AddSeconds(1);
            _prevTickTime = time;
            _currentTime = time;
            _nextTickTime = time;
        }

        protected override bool IsLogicSupported(ILogic<ISemiPeriodicLogicDriverCtl> logic)
        {
            return logic is ISemiPeriodicLogic;
        }

        protected override bool InvokeStart(ILogic<ISemiPeriodicLogicDriverCtl> logic)
        {
            _prevTickTime = _currentTime;
            _nextTickTime = _currentTime;
            return logic.LogicStarted(this);
        }

        protected override void InvokeTick(ILogic<ISemiPeriodicLogicDriverCtl> logic)
        {
            var delay = ((ISemiPeriodicLogic)logic).LogicTick(this);
            if (delay < TimeSpan.Zero)
            {
                throw new InvalidOperationException("The returned delay must be non-negative.");
            }
            _nextTickTime = _prevTickTime + delay;
        }

        void ITickRescheduleSource.RequestImmediateTick()
        {
            if (_nextTickTime > _currentTime)
            {
                _nextTickTime = _currentTime;
            }

            ImmediateTickRequested?.Invoke();
        }
    }
}