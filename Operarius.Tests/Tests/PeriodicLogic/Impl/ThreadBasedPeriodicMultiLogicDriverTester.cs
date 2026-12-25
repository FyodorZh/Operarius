namespace Operarius.Tests
{
    public class ThreadBasedPeriodicMultiLogicDriverTester : PeriodicLogicDriverTester
    {
        protected override ILogicDriver<IPeriodicLogicDriverCtl> GetDriver()
        {
            return new ThreadBasedPeriodicMultiLogicDriver(NowDateTimeProvider.Instance, TimeSpan.FromMilliseconds(10));
        }
    }
}
