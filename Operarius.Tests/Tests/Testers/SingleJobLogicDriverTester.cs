namespace Operarius.Tests
{
    public class SingleJobLogicDriverTester
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        [TestCase(LogicStartResult.Success)]
        [TestCase(LogicStartResult.FailedToStart)]
        [TestCase(LogicStartResult.DriverIsNotActive)]
        public void FirstStart_DelegatesToCoreAndReturnsResult(LogicStartResult coreResult)
        {
            var core = new FakeLogicDriver { StartResult = coreResult };
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var logic = new SemiPeriodicTestLogic();

            LogicStartResult result = driver.Start(logic);

            Assert.That(result, Is.EqualTo(coreResult));
            Assert.That(core.StartCallCount, Is.EqualTo(1));
            Assert.That(core.LastStartedLogic, Is.SameAs(logic));
        }

        [Test]
        public void SecondStartWhileRunning_ReturnsCapacityExceeded()
        {
            var core = new FakeLogicDriver();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var firstLogic = new SemiPeriodicTestLogic();
            var secondLogic = new SemiPeriodicTestLogic();

            Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.CapacityExceeded));
            Assert.That(core.StartCallCount, Is.EqualTo(1));
            Assert.That(core.LastStartedLogic, Is.SameAs(firstLogic));
        }

        [TestCase(LogicStartResult.FailedToStart)]
        [TestCase(LogicStartResult.DriverIsNotActive)]
        public void Start_AfterFailedFirstStart_StillReturnsCapacityExceeded(LogicStartResult firstResult)
        {
            var core = new FakeLogicDriver { StartResult = firstResult };
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var firstLogic = new SemiPeriodicTestLogic();
            var secondLogic = new SemiPeriodicTestLogic();

            var firstStartResult = driver.Start(firstLogic);
            var secondStartResult = driver.Start(secondLogic);

            Assert.That(firstStartResult, Is.EqualTo(firstResult));
            Assert.That(secondStartResult, Is.EqualTo(LogicStartResult.CapacityExceeded));
            Assert.That(core.StartCallCount, Is.EqualTo(1));
        }

        [Test]
        public void Start_AfterLogicStopped_ReturnsCapacityExceeded()
        {
            var core = new FakeLogicDriver();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var firstLogic = new SemiPeriodicTestLogic();
            var secondLogic = new SemiPeriodicTestLogic();

            Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
            core.RaiseLogicStopped(firstLogic);

            Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.CapacityExceeded));
            Assert.That(core.StartCallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task Start_AfterFinish_ReturnsCapacityExceeded()
        {
            var core = new FakeLogicDriver();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var firstLogic = new SemiPeriodicTestLogic();
            var secondLogic = new SemiPeriodicTestLogic();

            Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
            await driver.Finish();

            Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.CapacityExceeded));
            Assert.That(core.StartCallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task ConcurrentStart_OnlyOneDelegatesToCore()
        {
            for (int i = 0; i < 10; i++)
            {
                var core = new FakeLogicDriver();
                var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
                var firstLogic = new SemiPeriodicTestLogic();
                var secondLogic = new SemiPeriodicTestLogic();

                var results = await Task.WhenAll(
                    Task.Run(() => driver.Start(firstLogic)),
                    Task.Run(() => driver.Start(secondLogic)));

                Assert.That(
                    results.OrderBy(r => r),
                    Is.EqualTo(new[] { LogicStartResult.Success, LogicStartResult.CapacityExceeded }.OrderBy(r => r)));
                Assert.That(core.StartCallCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void LogicStopped_ForwardsSameLogicAndCallsCoreFinish()
        {
            var core = new FakeLogicDriver();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var logic = new SemiPeriodicTestLogic();
            ILogic<ISemiPeriodicLogicDriverCtl>? forwardedLogic = null;
            bool finishWasCalledBeforeEvent = false;
            driver.LogicStopped += stoppedLogic =>
            {
                forwardedLogic = stoppedLogic;
                finishWasCalledBeforeEvent = core.FinishCallCount == 1;
            };

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            core.RaiseLogicStopped(logic);

            Assert.That(forwardedLogic, Is.SameAs(logic));
            Assert.That(finishWasCalledBeforeEvent, Is.True);
            Assert.That(core.FinishCallCount, Is.EqualTo(1));
        }

        [Test]
        public void ErrorStream_ForwardsCoreErrors()
        {
            var core = new FakeLogicDriver();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            Exception? forwardedError = null;
            driver.ErrorStream += error => forwardedError = error;
            var expected = new InvalidOperationException("core error");

            core.RaiseError(expected);

            Assert.That(forwardedError, Is.SameAs(expected));
        }

        [Test]
        public void FinishAndWaitForFinish_ForwardToCore()
        {
            var finishTask = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously).Task;
            var waitTask = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously).Task;
            var core = new FakeLogicDriver
            {
                FinishResult = finishTask,
                WaitForFinishResult = waitTask
            };
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);

            Assert.That(driver.Finish(), Is.SameAs(finishTask));
            Assert.That(driver.WaitForFinish(), Is.SameAs(waitTask));
            Assert.That(core.FinishCallCount, Is.EqualTo(1));
            Assert.That(core.WaitForFinishCallCount, Is.EqualTo(1));
        }

        [Test]
        public async Task CoreFinishFault_ReportedViaErrorStream()
        {
            var core = new FakeLogicDriver
            {
                FinishResult = Task.FromException(new InvalidOperationException("finish failed"))
            };
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var logic = new SemiPeriodicTestLogic();
            var errorTcs = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
            ILogic<ISemiPeriodicLogicDriverCtl>? forwardedLogic = null;
            driver.ErrorStream += error => errorTcs.TrySetResult(error);
            driver.LogicStopped += stoppedLogic => forwardedLogic = stoppedLogic;

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            core.RaiseLogicStopped(logic);

            Exception error = await errorTcs.Task.WaitAsync(Timeout);
            Assert.That(forwardedLogic, Is.SameAs(logic));
            Assert.That(error, Is.InstanceOf<AggregateException>());
            Assert.That(error.InnerException, Is.InstanceOf<InvalidOperationException>());
        }

        private sealed class FakeLogicDriver : ILogicDriver<ISemiPeriodicLogicDriverCtl>
        {
            public LogicStartResult StartResult { get; set; } = LogicStartResult.Success;
            public Task FinishResult { get; set; } = Task.CompletedTask;
            public Task WaitForFinishResult { get; set; } = Task.CompletedTask;
            public int StartCallCount { get; private set; }
            public int FinishCallCount { get; private set; }
            public int WaitForFinishCallCount { get; private set; }
            public ILogic<ISemiPeriodicLogicDriverCtl>? LastStartedLogic { get; private set; }

            public event Action<ILogic<ISemiPeriodicLogicDriverCtl>>? LogicStopped;
            public event Action<Exception>? ErrorStream;

            public LogicStartResult Start(ILogic<ISemiPeriodicLogicDriverCtl> logic)
            {
                StartCallCount++;
                LastStartedLogic = logic;
                return StartResult;
            }

            public Task Finish()
            {
                FinishCallCount++;
                return FinishResult;
            }

            public Task WaitForFinish()
            {
                WaitForFinishCallCount++;
                return WaitForFinishResult;
            }

            public void RaiseLogicStopped(ILogic<ISemiPeriodicLogicDriverCtl> logic)
            {
                LogicStopped?.Invoke(logic);
            }

            public void RaiseError(Exception exception)
            {
                ErrorStream?.Invoke(exception);
            }
        }
    }
}
