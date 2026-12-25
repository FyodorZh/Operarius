namespace Operarius.Tests
{
    internal abstract class OuterDrivenMultiLogicDriverWrapper<TLogicDriverCtl, TCore> : ILogicDriverWrapper<TLogicDriverCtl>
        where TLogicDriverCtl : class, ILogicDriverCtl
        where TCore : class, ILogicDriver<TLogicDriverCtl>, ILogic<ISemiPeriodicLogicDriverCtl>
    {
        private readonly Func<TCore> _coreFactory;
        private readonly IDateTimeProvider _timeProvider;
        private TCore? _core;
        private ThreadBasedSemiPeriodicLogicDriver? _outer;
        private Task? _finishTask;

        protected OuterDrivenMultiLogicDriverWrapper(
            Func<TCore> coreFactory,
            IDateTimeProvider timeProvider)
        {
            _coreFactory = coreFactory;
            _timeProvider = timeProvider;
        }

        public ILogicDriver<TLogicDriverCtl> Driver =>
            _core ?? throw new InvalidOperationException("WaitForStart must be awaited before using Driver.");

        public Task WaitForStart()
        {
            if (_core == null)
            {
                _core = _coreFactory();
                _outer = new ThreadBasedSemiPeriodicLogicDriver(_timeProvider, true);
                var result = _outer.Start(_core);
                Assert.That(result, Is.EqualTo(LogicStartResult.Success));
            }
            return Task.CompletedTask;
        }

        public Task WaitForFinish()
        {
            if (_core == null)
            {
                return Task.CompletedTask;
            }
            return _finishTask ??= FinishAsync();
        }

        private async Task FinishAsync()
        {
            Task coreWaitTask = _core!.WaitForFinish();
            await _outer!.Finish();
            await coreWaitTask;
        }
    }
}
