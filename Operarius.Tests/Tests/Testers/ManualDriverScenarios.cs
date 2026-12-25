namespace Operarius.Tests
{
    internal static class ManualDriverScenarios
    {
        public static async Task StopNowDetachesLogicAndAllowsRestart<T>(
            ManualLogicDriverWrapper<T> wrapper,
            Func<PeriodicLikeTestLogic<T>> logicFactory,
            TimeSpan timeout)
            where T : class, ILogicDriverCtl
        {
            var driver = wrapper.Driver;
            var observer = new LogicDriverTestObserver<T>(driver);
            var firstLogic = logicFactory();
            Task firstStopped = observer.WaitForLogicStopped(firstLogic);

            Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
            wrapper.StopNow();
            await firstStopped.WaitAsync(timeout);

            Assert.That(firstLogic.StartInvoked, Is.True);
            Assert.That(firstLogic.StopInvoked, Is.True);
            Assert.That(firstLogic.TickInvoked, Is.LessThan(firstLogic.TicksCount));
            Assert.That(observer.GetStopCount(firstLogic), Is.EqualTo(1));

            var secondLogic = logicFactory();
            Task secondStopped = observer.WaitForLogicStopped(secondLogic);

            Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.Success));
            await secondStopped.WaitAsync(timeout);

            Assert.That(secondLogic.StartInvoked, Is.True);
            Assert.That(secondLogic.StopInvoked, Is.True);
            Assert.That(secondLogic.TickInvoked, Is.EqualTo(secondLogic.TicksCount));
            Assert.That(observer.GetStopCount(secondLogic), Is.EqualTo(1));
            Assert.That(observer.Errors, Is.Empty);
        }
    }
}
