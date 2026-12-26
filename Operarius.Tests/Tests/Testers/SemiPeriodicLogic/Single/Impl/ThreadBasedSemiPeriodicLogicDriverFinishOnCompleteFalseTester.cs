namespace Operarius.Tests
{
    public class ThreadBasedSemiPeriodicLogicDriverFinishOnCompleteFalseTester : SemiPeriodicLogicDriverTester
    {
        [Test]
        public Task CanRestartAfterStop()
        {
            return RestartAfterStopScenario();
        }

        [Test]
        public Task StartAfterFinishReturnsDriverIsNotActive()
        {
            return RunWithWrapper(async wrapper =>
            {
                await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);

                Assert.That(
                    wrapper.Driver.Start(new SemiPeriodicTestLogic()),
                    Is.EqualTo(LogicStartResult.DriverIsNotActive));
            });
        }

        protected override ILogicDriverWrapper<ISemiPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ThreadedLogicDriverWrapper<ISemiPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(() => new ThreadBasedSemiPeriodicLogicDriver(
                    UtcNowDateTimeProvider.Instance,
                    false))
            {
            }
        }
    }
}
