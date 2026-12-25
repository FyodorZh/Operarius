namespace Operarius.Tests
{
    public class ThreadBasedSemiPeriodicLogicDriverTester : SemiPeriodicLogicDriverTester
    {
        protected override ILogicDriver<ISemiPeriodicLogicDriverCtl> GetDriver()
        {
            return new ThreadBasedSemiPeriodicLogicDriver(UtcNowDateTimeProvider.Instance, true);
        }
    }
}
