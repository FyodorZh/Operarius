namespace Operarius.Tests
{
    internal abstract class ThreadedLogicDriverWrapper<TLogicDriverCtl> : ILogicDriverWrapper<TLogicDriverCtl>
        where TLogicDriverCtl : class, ILogicDriverCtl
    {
        private readonly Func<ILogicDriver<TLogicDriverCtl>> _driverFactory;
        private ILogicDriver<TLogicDriverCtl>? _driver;
        private Task? _finishTask;

        protected ThreadedLogicDriverWrapper(Func<ILogicDriver<TLogicDriverCtl>> driverFactory)
        {
            _driverFactory = driverFactory;
        }

        public ILogicDriver<TLogicDriverCtl> Driver =>
            _driver ?? throw new InvalidOperationException("WaitForStart must be awaited before using Driver.");

        public Task WaitForStart()
        {
            if (_driver == null)
            {
                _driver = _driverFactory();
            }
            return Task.CompletedTask;
        }

        public Task WaitForFinish()
        {
            if (_driver == null)
            {
                return Task.CompletedTask;
            }
            return _finishTask ??= _driver.Finish();
        }
    }
}
