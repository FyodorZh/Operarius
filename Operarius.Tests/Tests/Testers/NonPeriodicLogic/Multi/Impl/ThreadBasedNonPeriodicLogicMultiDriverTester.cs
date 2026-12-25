namespace Operarius.Tests
{
    public class ThreadBasedNonPeriodicLogicMultiDriverTester : NonPeriodicLogicMultiDriverTester
    {
        protected override ILogicDriverWrapper<INonPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ThreadedLogicDriverWrapper<INonPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(() => new ThreadBasedNonPeriodicLogicMultiDriver(
                    NowDateTimeProvider.Instance))
            {
            }
        }
    }
}
