namespace Operarius.Tests
{
    public class ThreadBasedNonPeriodicLogicMultiDriverTester : NonPeriodicLogicDriverTester
    {
        protected override ILogicDriver<INonPeriodicLogicDriverCtl> GetDriver()
        {
            return new ThreadBasedNonPeriodicLogicMultiDriver(NowDateTimeProvider.Instance);
        }
    }
}
