namespace Operarius.Tests
{
    internal abstract class ManualLogicDriverWrapper<TLogicDriverCtl> : ILogicDriverWrapper<TLogicDriverCtl>
        where TLogicDriverCtl : class, ILogicDriverCtl
    {
        private readonly PeriodicLikeLogicManualDriver<TLogicDriverCtl> _coreDriver;
        private readonly DriverFacade _driver;
        private readonly object _driverLock = new();
        private CancellationTokenSource? _pumpCts;
        private Task? _pumpTask;
        private Task? _finishTask;
        private volatile bool _allowTicks;

        protected ManualLogicDriverWrapper(PeriodicLikeLogicManualDriver<TLogicDriverCtl> driver)
        {
            _coreDriver = driver;
            _driver = new DriverFacade(this);
        }

        public ILogicDriver<TLogicDriverCtl> Driver => _driver;

        public Task WaitForStart()
        {
            if (_pumpTask != null)
            {
                return Task.CompletedTask;
            }

            _pumpCts = new CancellationTokenSource();
            _pumpTask = Task.Run(() => PumpAsync(_pumpCts.Token));
            return Task.CompletedTask;
        }

        public Task WaitForFinish()
        {
            return _finishTask ??= FinishAsync();
        }

        public void StopNow()
        {
            lock (_driverLock)
            {
                _allowTicks = false;
                if (_coreDriver.IsRunning)
                {
                    _coreDriver.StopNow();
                }
            }
        }

        private async Task PumpAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    lock (_driverLock)
                    {
                        if (_allowTicks && !_coreDriver.Tick(DateTime.UtcNow))
                        {
                            _allowTicks = false;
                        }
                    }

                    await Task.Delay(1, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task FinishAsync()
        {
            _pumpCts?.Cancel();
            if (_pumpTask != null)
            {
                await _pumpTask;
            }

            lock (_driverLock)
            {
                _allowTicks = false;
                if (_coreDriver.IsRunning)
                {
                    _coreDriver.StopNow();
                }
            }

            Assert.That(_coreDriver.IsRunning, Is.False);
            Assert.That(_coreDriver.Tick(_coreDriver.CurrentTime + TimeSpan.FromHours(1)), Is.False);

            _pumpCts?.Dispose();
        }

        private sealed class DriverFacade : ILogicDriver<TLogicDriverCtl>
        {
            private readonly ManualLogicDriverWrapper<TLogicDriverCtl> _owner;

            public DriverFacade(ManualLogicDriverWrapper<TLogicDriverCtl> owner)
            {
                _owner = owner;
            }

            public event Action<ILogic<TLogicDriverCtl>>? LogicStopped
            {
                add => _owner._coreDriver.LogicStopped += value;
                remove => _owner._coreDriver.LogicStopped -= value;
            }

            public event Action<Exception>? ErrorStream
            {
                add => _owner._coreDriver.ErrorStream += value;
                remove => _owner._coreDriver.ErrorStream -= value;
            }

            public LogicStartResult Start(ILogic<TLogicDriverCtl> logic)
            {
                lock (_owner._driverLock)
                {
                    var result = _owner._coreDriver.Start(logic);
                    if (result == LogicStartResult.Success)
                    {
                        _owner._allowTicks = true;
                    }
                    return result;
                }
            }

            public Task Finish()
            {
                return ((ILogicDriver<TLogicDriverCtl>)_owner._coreDriver).Finish();
            }

            public Task WaitForFinish()
            {
                return ((ILogicDriver<TLogicDriverCtl>)_owner._coreDriver).WaitForFinish();
            }
        }
    }
}
