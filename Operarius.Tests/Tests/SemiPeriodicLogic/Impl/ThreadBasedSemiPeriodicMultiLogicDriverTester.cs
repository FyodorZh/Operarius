namespace Operarius.Tests
{
    public class ThreadBasedSemiPeriodicMultiLogicDriverTester : SemiPeriodicLogicDriverTester
    {
        protected override ILogicDriver<ISemiPeriodicLogicDriverCtl> GetDriver()
        {
            return new ThreadBasedSemiPeriodicMultiLogicDriver(UtcNowDateTimeProvider.Instance);
        }
    }
}
