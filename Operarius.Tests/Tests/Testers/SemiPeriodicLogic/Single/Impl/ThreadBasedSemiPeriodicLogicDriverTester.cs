namespace Operarius.Tests
{
    public class ThreadBasedSemiPeriodicLogicDriverTester : SemiPeriodicLogicDriverTester
    {
        protected override ILogicDriverWrapper<ISemiPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ThreadedLogicDriverWrapper<ISemiPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(() => new ThreadBasedSemiPeriodicLogicDriver(
                    UtcNowDateTimeProvider.Instance,
                    true))
            {
            }
        }
    }
}
