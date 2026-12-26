namespace Operarius.Tests
{
    public class ThreadBasedSemiPeriodicMultiLogicDriverTester : SemiPeriodicLogicMultiDriverTester
    {
        protected override ILogicDriverWrapper<ISemiPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ThreadedLogicDriverWrapper<ISemiPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(() => new ThreadBasedSemiPeriodicMultiLogicDriver(
                    UtcNowDateTimeProvider.Instance))
            {
            }
        }
    }
}
