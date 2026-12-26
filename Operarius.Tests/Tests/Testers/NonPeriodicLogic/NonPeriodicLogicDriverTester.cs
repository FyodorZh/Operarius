namespace Operarius.Tests
{
    public abstract class NonPeriodicLogicDriverTester : LogicDriverTester<NonPeriodicTestLogic, INonPeriodicLogicDriverCtl>
    {
        [Test]
        public Task RejectsLogicWithoutNonPeriodicContract()
        {
            return RunWithWrapper(wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<INonPeriodicLogicDriverCtl>(driver);
                var foreignLogic = new ForeignLogic();

                Assert.That(driver.Start(foreignLogic), Is.EqualTo(LogicStartResult.FailedToStart));
                Assert.That(foreignLogic.StartInvoked, Is.False);
                Assert.That(foreignLogic.StopInvoked, Is.False);
                Assert.That(observer.TotalStopCount, Is.EqualTo(0));
                Assert.That(observer.Errors, Is.Empty);
                return Task.CompletedTask;
            });
        }

        [Test]
        public Task DoesNotTickWithoutRequest()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<INonPeriodicLogicDriverCtl>(driver);
                var logic = new ControlledNonPeriodicTestLogic { TicksCount = 1 };
                Task stopped = observer.WaitForLogicStopped(logic);

                Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));

                await Task.Delay(30);

                Assert.That(logic.StartInvoked, Is.True);
                Assert.That(logic.TickInvoked, Is.EqualTo(0));
                Assert.That(logic.StopInvoked, Is.False);

                logic.RequestInvocation();
                await stopped.WaitAsync(WaitForStopTimeout);

                Assert.That(logic.StopInvoked, Is.True);
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
                Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        [Test]
        public Task RepeatedRequestsAreCoalesced()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<INonPeriodicLogicDriverCtl>(driver);
                var logic = new ControlledNonPeriodicTestLogic
                {
                    TicksCount = 2,
                    RequestsOnFirstTick = 10
                };
                Task stopped = observer.WaitForLogicStopped(logic);

                Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
                logic.RequestInvocation();
                await stopped.WaitAsync(WaitForStopTimeout);

                Assert.That(logic.StartInvoked, Is.True);
                Assert.That(logic.StopInvoked, Is.True);
                Assert.That(logic.TickInvoked, Is.EqualTo(2));
                Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        private sealed class ForeignLogic : ILogic<INonPeriodicLogicDriverCtl>
        {
            public bool StartInvoked;
            public bool StopInvoked;

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                StartInvoked = true;
                return true;
            }

            public void LogicStopped()
            {
                StopInvoked = true;
            }
        }

        private sealed class ControlledNonPeriodicTestLogic : INonPeriodicLogic
        {
            private INonPeriodicLogicDriverCtl? _driver;

            public int TicksCount { get; init; } = 1;
            public int RequestsOnFirstTick { get; init; }
            public bool StartInvoked { get; private set; }
            public bool StopInvoked { get; private set; }
            public int TickInvoked { get; private set; }

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                _driver = driver;
                StartInvoked = true;
                return true;
            }

            public void LogicStopped()
            {
                StopInvoked = true;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
                TickInvoked++;
                if (TickInvoked >= TicksCount)
                {
                    driver.Stop();
                    return;
                }

                if (TickInvoked == 1)
                {
                    for (int i = 0; i < RequestsOnFirstTick; i++)
                    {
                        driver.RequestInvocation();
                    }
                }
            }

            public void RequestInvocation()
            {
                _driver!.RequestInvocation();
            }
        }
    }
}
