namespace Operarius.Tests
{
    public class ThreadBasedPeriodicMultiLogicDriverTester : PeriodicLogicDriverTester
    {
        protected override ILogicDriverWrapper<IPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ThreadedLogicDriverWrapper<IPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(() => new ThreadBasedPeriodicMultiLogicDriver(
                    NowDateTimeProvider.Instance,
                    TimeSpan.FromMilliseconds(10)))
            {
            }
        }
    }
}
