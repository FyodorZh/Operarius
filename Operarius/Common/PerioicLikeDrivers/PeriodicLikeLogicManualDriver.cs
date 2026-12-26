using System;
using System.Threading;
using System.Threading.Tasks;

namespace Operarius
{
    public abstract class PeriodicLikeLogicManualDriver<TLogicDriverCtl> : ILogicDriver<TLogicDriverCtl>, ILogicDriverCtl
        where TLogicDriverCtl : class, ILogicDriverCtl
    {
        private ILogic<TLogicDriverCtl>? _logic;
        private volatile bool _intentionToStop;
        private int _inTick;
        
        protected DateTime _currentTime = DateTime.MinValue;
        protected DateTime _prevTickTime = DateTime.MinValue;
        protected DateTime _nextTickTime = DateTime.MinValue;
        
        public event Action<ILogic<TLogicDriverCtl>>? LogicStopped;
        public event Action<Exception>? ErrorStream;
        
        public DateTime NextTickTime => _nextTickTime;
        
        public DateTime CurrentTime => _currentTime;
        
        public bool IsRunning => Volatile.Read(ref _logic) != null;
        
        protected abstract bool InvokeStart(ILogic<TLogicDriverCtl> logic);
        protected abstract void InvokeTick(ILogic<TLogicDriverCtl> logic);

        protected virtual bool IsLogicSupported(ILogic<TLogicDriverCtl> logic)
        {
            return true;
        }
        
        public LogicStartResult Start(ILogic<TLogicDriverCtl> logic)
        {
            if (!IsLogicSupported(logic))
            {
                return LogicStartResult.FailedToStart;
            }

            if (Interlocked.CompareExchange(ref _logic, logic, null) == null)
            {
                _intentionToStop = false;
                try
                {
                    if (!InvokeStart(logic))
                    {
                        StopLogic(logic);
                        return LogicStartResult.FailedToStart;
                    }
                }
                catch (Exception ex)
                {
                    ReportError(ex);
                    StopLogic(logic);
                    return LogicStartResult.FailedToStart;
                }

                return LogicStartResult.Success;
            }
            return LogicStartResult.CapacityExceeded;
        }

        Task ILogicDriver<TLogicDriverCtl>.Finish()
        {
            throw new NotSupportedException();
        }
        
        Task ILogicDriver<TLogicDriverCtl>.WaitForFinish()
        {
            throw new NotSupportedException();
        }
        
        public bool Tick()
        {
            return Tick(_nextTickTime);
        }

        public bool Tick(DateTime now)
        {
            _currentTime = now;
            if (Interlocked.CompareExchange(ref _inTick, 1, 0) != 0)
            {
                return Volatile.Read(ref _logic) != null;
            }

            try
            {
                return DoTick();
            }
            finally
            {
                Volatile.Write(ref _inTick, 0);
            }
        }
        
        protected bool DoTick()
        {
            var logic = Volatile.Read(ref _logic);
            if (logic != null)
            {
                if (!_intentionToStop && _currentTime >= _nextTickTime)
                {
                    _prevTickTime = _currentTime;
                    try
                    {
                        InvokeTick(logic);
                    }
                    catch (Exception e)
                    {
                        ReportError(e);
                        StopLogic(logic);
                        return false;
                    }
                }

                if (_intentionToStop)
                {
                    StopLogic(logic);
                    return false;
                }
                
                return true;
            }
            _intentionToStop = false;
            return false;
        }

        void ILogicDriverCtl.Stop()
        {
            _intentionToStop = true;
        }

        public void StopNow()
        {
            _intentionToStop = true;
            if (Interlocked.CompareExchange(ref _inTick, 1, 0) != 0)
            {
                return;
            }

            try
            {
                DoTick();
            }
            finally
            {
                Volatile.Write(ref _inTick, 0);
            }
        }

        private void StopLogic(ILogic<TLogicDriverCtl> logic)
        {
            Interlocked.Exchange(ref _logic, null);
            _intentionToStop = false;

            try
            {
                logic.LogicStopped();
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }

            ReportLogicStopped(logic);
        }
        
        private void ReportLogicStopped(ILogic<TLogicDriverCtl> logic)
        {
            try
            {
                LogicStopped?.Invoke(logic);
            }
            catch
            {
                // ignored
            }
        }
        
        private void ReportError(Exception exception)
        {
            try
            {
                ErrorStream?.Invoke(exception);
            }
            catch
            {
                // ignored
            }
        }
    }
}