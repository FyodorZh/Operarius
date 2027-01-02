using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Actuarius.Collections;
using Actuarius.Concurrent;

namespace Operarius
{
    public class ThreadBasedNonPeriodicLogicMultiDriver : ILogicDriver<INonPeriodicLogicDriverCtl>
    {
        private readonly IDateTimeProvider _timeProvider;
        private readonly AutoResetEvent _resetEvent;

        private readonly ConcurrentQueueValve<NonPeriodicLogicDriverCtl> _logicsToAdd;
        private readonly ConcurrentQueueValve<NonPeriodicLogicDriverCtl> _logicsToInvoke;
        private readonly ConcurrentQueueValve<NonPeriodicLogicDriverCtl> _logicsToStop;

        private readonly HashSet<NonPeriodicLogicDriverCtl> _logics = new();

        private readonly TaskCompletionSource<int> _finishTcs = new ();

        private readonly Action<ILogic<INonPeriodicLogicDriverCtl>> _logicStoppedReport;
        private readonly Action<Exception> _errorReport;

        private readonly object _lifecycleLock = new();
        private int _activeStarts;

        private int _intentionToDestroy;

        public event Action<ILogic<INonPeriodicLogicDriverCtl>>? LogicStopped;
        public event Action<Exception>? ErrorStream;

        public ThreadBasedNonPeriodicLogicMultiDriver(IDateTimeProvider timeProvider)
        {
            _timeProvider = timeProvider;
            _errorReport = ReportError;
            _logicStoppedReport = ReportLogicStopped;

            _logicsToAdd = new ConcurrentQueueValve<NonPeriodicLogicDriverCtl>(
                new SystemConcurrentQueue<NonPeriodicLogicDriverCtl>(),
                d => d.StopRightNow(),
                _errorReport);
            _logicsToInvoke = new ConcurrentQueueValve<NonPeriodicLogicDriverCtl>(
                new SystemConcurrentQueue<NonPeriodicLogicDriverCtl>(),
                _ => { },
                _errorReport);
            _logicsToStop = new ConcurrentQueueValve<NonPeriodicLogicDriverCtl>(
                new SystemConcurrentQueue<NonPeriodicLogicDriverCtl>(),
                _ => { },
                _errorReport);

            _resetEvent = new AutoResetEvent(false);
            var thread = new Thread(Work, 256 * 1024);
            thread.Start();
        }

        private void Work()
        {
            while (true)
            {
                _resetEvent.WaitOne();

                bool finish = false;
                while (true)
                {
                    if (Volatile.Read(ref _intentionToDestroy) == 1)
                    {
                        finish = true;
                        break;
                    }

                    DrainAdds();
                    DrainStops();

                    if (Volatile.Read(ref _intentionToDestroy) == 1)
                    {
                        finish = true;
                        break;
                    }

                    if (!_logicsToInvoke.TryPop(out var logicToInvoke))
                    {
                        break;
                    }

                    logicToInvoke.Tick();
                }

                if (finish)
                {
                    FinishWork();
                    break;
                }
            }

            _finishTcs.TrySetResult(0);
        }

        private void DrainAdds()
        {
            while (_logicsToAdd.TryPop(out var logicToAdd))
            {
                _logics.Add(logicToAdd);
            }
        }

        private void DrainStops()
        {
            while (_logicsToStop.TryPop(out var logicToStop))
            {
                _logics.Remove(logicToStop);
                logicToStop.StopRightNow();
            }
        }

        private void FinishWork()
        {
            _logicsToAdd.CloseValve();
            _logicsToStop.CloseValve();
            _logicsToInvoke.CloseValve();

            foreach (var logic in _logics)
            {
                logic.StopRightNow();
            }
            _logics.Clear();

            lock (_lifecycleLock)
            {
                while (_activeStarts > 0)
                {
                    Monitor.Wait(_lifecycleLock);
                }
            }
        }

        LogicStartResult ILogicRunner<INonPeriodicLogicDriverCtl>.Start(ILogic<INonPeriodicLogicDriverCtl> logic)
        {
            lock (_lifecycleLock)
            {
                if (Volatile.Read(ref _intentionToDestroy) != 0)
                {
                    return LogicStartResult.DriverIsNotActive;
                }

                if (logic is not INonPeriodicLogic)
                {
                    return LogicStartResult.FailedToStart;
                }

                _activeStarts++;
            }

            try
            {
                var nonPeriodicLogic = (INonPeriodicLogic)logic;
                var driver = new NonPeriodicLogicDriverCtl(this);
                var res = driver.Start(nonPeriodicLogic);
                if (res == LogicStartResult.Success)
                {
                    bool activated =
                        _logicsToAdd.EnqueueEx(driver) == ValveEnqueueResult.Ok &&
                        driver.Activate();

                    if (activated)
                    {
                        _resetEvent.Set();
                        return LogicStartResult.Success;
                    }

                    driver.StopRightNow();
                    return LogicStartResult.DriverIsNotActive;
                }

                return res;
            }
            finally
            {
                lock (_lifecycleLock)
                {
                    _activeStarts--;
                    if (_activeStarts == 0)
                    {
                        Monitor.PulseAll(_lifecycleLock);
                    }
                }
            }
        }

        Task ILogicDriver<INonPeriodicLogicDriverCtl>.Finish()
        {
            lock (_lifecycleLock)
            {
                Volatile.Write(ref _intentionToDestroy, 1);
            }
            _resetEvent.Set();
            return ((ILogicDriver<INonPeriodicLogicDriverCtl>)this).WaitForFinish();
        }

        Task ILogicDriver<INonPeriodicLogicDriverCtl>.WaitForFinish()
        {
            return _finishTcs.Task;
        }

        private void EnqueueInvocation(NonPeriodicLogicDriverCtl logic)
        {
            _logicsToInvoke.Put(logic);
            _resetEvent.Set();
        }

        private void EnqueueStop(NonPeriodicLogicDriverCtl logic)
        {
            _logicsToStop.Put(logic);
            _resetEvent.Set();
        }

        private void RemoveLogic(NonPeriodicLogicDriverCtl logic)
        {
            _logics.Remove(logic);
        }

        private void ReportLogicStopped(ILogic<INonPeriodicLogicDriverCtl> logic)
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

        private enum LogicDriverState
        {
            Starting,
            Running,
            Stopped
        }

        private class NonPeriodicLogicDriverCtl : INonPeriodicLogicDriverCtl
        {
            private readonly ThreadBasedNonPeriodicLogicMultiDriver _owner;
            private readonly object _gate = new();

            private INonPeriodicLogic? _logic;
            private LogicDriverState _state = LogicDriverState.Starting;
            private bool _stopRequested;
            private bool _invocationRequested;

            public NonPeriodicLogicDriverCtl(ThreadBasedNonPeriodicLogicMultiDriver owner)
            {
                _owner = owner;
            }

            public LogicStartResult Start(INonPeriodicLogic logic)
            {
                Volatile.Write(ref _logic, logic);
                try
                {
                    if (!logic.LogicStarted(this))
                    {
                        StopRightNow();
                        return LogicStartResult.FailedToStart;
                    }
                }
                catch (Exception ex)
                {
                    _owner._errorReport(ex);
                    StopRightNow();
                    return LogicStartResult.FailedToStart;
                }

                return LogicStartResult.Success;
            }

            public bool Activate()
            {
                bool queueStop = false;
                bool queueInvoke = false;

                lock (_gate)
                {
                    if (_state != LogicDriverState.Starting)
                    {
                        return false;
                    }

                    _state = LogicDriverState.Running;
                    if (_stopRequested)
                    {
                        queueStop = true;
                    }
                    else if (_invocationRequested)
                    {
                        queueInvoke = true;
                    }
                }

                if (queueStop)
                {
                    _owner.EnqueueStop(this);
                }
                else if (queueInvoke)
                {
                    _owner.EnqueueInvocation(this);
                }

                return true;
            }

            public void Tick()
            {
                lock (_gate)
                {
                    if (_state != LogicDriverState.Running || _stopRequested)
                    {
                        return;
                    }

                    _invocationRequested = false;
                }

                var logic = Volatile.Read(ref _logic);
                if (logic == null)
                {
                    return;
                }

                try
                {
                    logic.LogicTick(this);
                }
                catch (Exception ex)
                {
                    _owner._errorReport(ex);
                    _owner.RemoveLogic(this);
                    StopRightNow();
                }
            }

            public void StopRightNow()
            {
                lock (_gate)
                {
                    if (_state == LogicDriverState.Stopped)
                    {
                        return;
                    }

                    _state = LogicDriverState.Stopped;
                }

                var logic = Interlocked.Exchange(ref _logic, null);
                if (logic != null)
                {
                    try
                    {
                        logic.LogicStopped();
                    }
                    catch (Exception ex)
                    {
                        _owner._errorReport(ex);
                    }
                    _owner._logicStoppedReport(logic);
                }
            }

            DateTime ILogicDriverCtl.CurrentTime => _owner._timeProvider.Now;

            void ILogicDriverCtl.Stop()
            {
                bool queueStop = false;

                lock (_gate)
                {
                    if (_state == LogicDriverState.Stopped || _stopRequested)
                    {
                        return;
                    }

                    _stopRequested = true;
                    queueStop = _state == LogicDriverState.Running;
                }

                if (queueStop)
                {
                    _owner.EnqueueStop(this);
                }
            }

            void INonPeriodicLogicDriverCtl.RequestInvocation()
            {
                bool queueInvoke = false;

                lock (_gate)
                {
                    if (_state == LogicDriverState.Stopped || _stopRequested || _invocationRequested)
                    {
                        return;
                    }

                    _invocationRequested = true;
                    queueInvoke = _state == LogicDriverState.Running;
                }

                if (queueInvoke)
                {
                    _owner.EnqueueInvocation(this);
                }
            }
        }
    }
}
