using System.Diagnostics;

namespace Operarius.Tests
{
    public class AuditRegressionTests
    {
#if DEBUG
        [Test]
        public void PeriodicLogicChecker_ExceptionInCallbackDoesNotCorruptCriticalSection()
        {
            var failures = new List<string>();
            var logic = new PeriodicTestLogic { CrashOnTick = true };
            var checker = logic.Test(failures.Add);
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));

            Assert.That(checker.LogicStarted(driver), Is.True);
            Assert.That(() => checker.LogicTick(driver), Throws.Exception);

            // The checker must be usable after a callback exception: the critical
            // section must have been unwound and the lifecycle state left intact.
            logic.CrashOnTick = false;
            Assert.DoesNotThrow(() => checker.LogicTick(driver));
            Assert.DoesNotThrow(() => checker.LogicStopped());
            Assert.That(failures, Is.Empty);
        }

        [Test]
        public void PeriodicLogicChecker_StopBeforeStartIsReported()
        {
            var failures = new List<string>();
            var checker = new PeriodicTestLogic().Test(failures.Add);

            checker.LogicStopped();

            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(failures[0], Does.Match("(?i)(Started|Constructed|Stop)"));
        }
#endif

        [Test]
        public void ManualDriver_IdleStopDoesNotAffectNextLogic()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
            ((ILogicDriverCtl)driver).Stop();
            var logic = new PeriodicTestLogic { TicksCount = 1000 };

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Tick(DateTime.UtcNow), Is.True);
            Assert.That(logic.TickInvoked, Is.EqualTo(1));
            Assert.That(logic.StopInvoked, Is.False);
            Assert.That(driver.IsRunning, Is.True);
        }

        [Test]
        public void ManualDriver_StopDuringFailedStartDoesNotLeakToNextLogic()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
            var failing = new StopThenFailPeriodicLogic();

            Assert.That(driver.Start(failing), Is.EqualTo(LogicStartResult.FailedToStart));
            Assert.That(failing.StopCount, Is.EqualTo(1));

            var next = new PeriodicTestLogic { TicksCount = 1000 };
            Assert.That(driver.Start(next), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Tick(DateTime.UtcNow), Is.True);
            Assert.That(next.TickInvoked, Is.EqualTo(1));
            Assert.That(driver.IsRunning, Is.True);
        }

        [Test]
        public void ManualDriver_StopNowInsideTickReturnsNotRunning()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
            var logic = new StopNowInTickPeriodicLogic();

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            bool running = driver.Tick(DateTime.UtcNow);

            Assert.That(driver.IsRunning, Is.False);
            Assert.That(logic.StopInvoked, Is.True);
            Assert.That(running, Is.False);
        }

        [Test]
        public void ManualDriver_LogicStoppedEventSeesDetachedDriver()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
            var logic = new PeriodicTestLogic { TicksCount = 1 };
            bool? runningDuringEvent = null;
            driver.LogicStopped += _ => runningDuringEvent = driver.IsRunning;

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Tick(DateTime.UtcNow), Is.False);

            Assert.That(runningDuringEvent, Is.False);
        }

        [Test]
        public void ManualSemiPeriodicDriver_RestartDoesNotReusePreviousLogicDelay()
        {
            var driver = new ManualSemiPeriodicLogicDriver();
            var now = DateTime.MinValue.AddSeconds(1);
            var first = new SemiPeriodicTestLogic
            {
                TicksCount = 1,
                TickDelay = TimeSpan.FromHours(1)
            };

            Assert.That(driver.Start(first), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Tick(now), Is.False);

            var second = new SemiPeriodicTestLogic
            {
                TicksCount = 1000,
                TickDelay = TimeSpan.FromMilliseconds(5)
            };
            Assert.That(driver.Start(second), Is.EqualTo(LogicStartResult.Success));
            Assert.That(driver.Tick(now), Is.True);
            Assert.That(second.TickInvoked, Is.EqualTo(1));
        }

        [Test]
        public void ManualPeriodicDriver_RejectsLogicWithoutPeriodicContract()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
            var logic = new ForeignLogic<IPeriodicLogicDriverCtl>();

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.FailedToStart));
            Assert.That(logic.StartInvoked, Is.False);
        }

        [Test]
        public void ManualSemiPeriodicDriver_RejectsLogicWithoutSemiPeriodicContract()
        {
            var driver = new ManualSemiPeriodicLogicDriver();
            var logic = new ForeignLogic<ISemiPeriodicLogicDriverCtl>();

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.FailedToStart));
            Assert.That(logic.StartInvoked, Is.False);
        }

        [Test]
        public void PeriodicMultiLogicDriver_RejectsPeriodOutsideDateTimeRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PeriodicMultiLogicDriver(TimeSpan.FromDays(5_000_000)));
        }

        [Test]
        public void SemiPeriodicMultiDriver_NewLogicIsNotDelayedByLongExistingDelay()
        {
            var multi = new SemiPeriodicMultiLogicDriver();
            var outer = new ManualSemiPeriodicLogicDriver();
            var now = DateTime.MinValue.AddSeconds(1);
            var slow = new SemiPeriodicTestLogic
            {
                TicksCount = 1000,
                TickDelay = TimeSpan.FromHours(1)
            };
            var fast = new SemiPeriodicTestLogic
            {
                TicksCount = 1000,
                TickDelay = TimeSpan.FromMilliseconds(10)
            };

            try
            {
                Assert.That(outer.Start(multi), Is.EqualTo(LogicStartResult.Success));
                Assert.That(multi.Start(slow), Is.EqualTo(LogicStartResult.Success));
                Assert.That(outer.Tick(now), Is.True);
                Assert.That(slow.TickInvoked, Is.EqualTo(1));

                Assert.That(multi.Start(fast), Is.EqualTo(LogicStartResult.Success));
                Assert.That(outer.Tick(now.AddMilliseconds(10)), Is.True);
                Assert.That(fast.TickInvoked, Is.EqualTo(1));
            }
            finally
            {
                outer.StopNow();
            }
        }

        [Test]
        public async Task ThreadBasedSemiPeriodicDriver_FinishInterruptsPendingDelay()
        {
            var driver = new ThreadBasedSemiPeriodicLogicDriver(UtcNowDateTimeProvider.Instance, true);
            ILogicDriver<ISemiPeriodicLogicDriverCtl> core = driver;
            var logic = new BlockingTickSemiPeriodicLogic(TimeSpan.FromSeconds(4));

            try
            {
                Assert.That(core.Start(logic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(
                    logic.WaitForTickEntered(TimeSpan.FromSeconds(10)),
                    Is.True,
                    "The worker did not enter LogicTick in time.");

                // Request finish while the worker is blocked inside the logic tick,
                // then release it so the worker is about to enter the full pending
                // delay. This removes the timing window where Finish could race
                // with the end of an already-elapsed sleep.
                Task finishTask = core.Finish();
                logic.AllowTickToReturn();

                bool completedPromptly = finishTask.Wait(TimeSpan.FromSeconds(2));
                await finishTask.WaitAsync(TimeSpan.FromSeconds(10));

                Assert.That(
                    completedPromptly,
                    Is.True,
                    "Finish should wake the worker from its pending delay.");
                Assert.That(logic.StopInvoked, Is.True);
            }
            finally
            {
                logic.AllowTickToReturn();
                await core.Finish().WaitAsync(TimeSpan.FromSeconds(10));
            }
        }

        [Test]
        public async Task ThreadBasedSemiPeriodicDriver_RejectsNullTimeProvider()
        {
            ThreadBasedSemiPeriodicLogicDriver? created = null;
            try
            {
                Assert.Throws<ArgumentNullException>(() =>
                {
                    created = new ThreadBasedSemiPeriodicLogicDriver(null!, true);
                });
            }
            finally
            {
                if (created != null)
                {
                    await ((ILogicDriver<ISemiPeriodicLogicDriverCtl>)created)
                        .Finish()
                        .WaitAsync(TimeSpan.FromSeconds(10));
                }
            }
        }

        [Test]
        public async Task ThreadBasedNonPeriodicDriver_FinishPreemptsSelfRequestingLogic()
        {
            var driver = new ThreadBasedNonPeriodicLogicMultiDriver(UtcNowDateTimeProvider.Instance);
            ILogicDriver<INonPeriodicLogicDriverCtl> core = driver;
            var logic = new SelfRequestingNonPeriodicLogic { Run = true };
            bool completedPromptly = false;

            try
            {
                Assert.That(core.Start(logic), Is.EqualTo(LogicStartResult.Success));
                await WaitUntilAsync(() => logic.TickInvoked > 0, TimeSpan.FromSeconds(10));

                Task finishTask = core.Finish();
                completedPromptly = finishTask.Wait(TimeSpan.FromSeconds(2));
                logic.Run = false;
                await finishTask.WaitAsync(TimeSpan.FromSeconds(10));
            }
            finally
            {
                logic.Run = false;
                await core.Finish().WaitAsync(TimeSpan.FromSeconds(10));
            }

            Assert.That(completedPromptly, Is.True, "Finish should not be starved by continuously requested invocations.");
            Assert.That(logic.StopInvoked, Is.True);
        }

        [Test]
        public async Task ThreadBasedNonPeriodicDriver_FailedStartDoesNotTickDuringLogicStarted()
        {
            var driver = new ThreadBasedNonPeriodicLogicMultiDriver(UtcNowDateTimeProvider.Instance);
            ILogicDriver<INonPeriodicLogicDriverCtl> core = driver;
            var logic = new RequestDuringStartNonPeriodicLogic();
            LogicStartResult result;

            try
            {
                result = core.Start(logic);
            }
            finally
            {
                await core.Finish().WaitAsync(TimeSpan.FromSeconds(10));
            }

            Assert.That(result, Is.EqualTo(LogicStartResult.FailedToStart));
            Assert.That(logic.TickInvoked, Is.EqualTo(0));
        }

        [Test]
        public async Task ThreadBasedNonPeriodicDriver_StopDuringStartStopsLogicOnlyOnce()
        {
            var driver = new ThreadBasedNonPeriodicLogicMultiDriver(UtcNowDateTimeProvider.Instance);
            ILogicDriver<INonPeriodicLogicDriverCtl> core = driver;
            var logic = new StopDuringStartNonPeriodicLogic();
            var driverStopEvents = new TestCounter();
            core.LogicStopped += stopped =>
            {
                if (ReferenceEquals(stopped, logic))
                {
                    driverStopEvents.Increment();
                }
            };
            Task<LogicStartResult>? startTask = null;
            LogicStartResult result = default;

            try
            {
                startTask = Task.Run(() => core.Start(logic));
                Assert.That(
                    logic.WaitForStartEntered(TimeSpan.FromSeconds(10)),
                    Is.True,
                    "Start did not enter LogicStarted in time.");

                // Give the worker a bounded opportunity to process the stop request
                // while LogicStarted is still blocked. A serialized correct
                // implementation will not invoke callbacks during LogicStarted, so
                // timeout here must not fail the test; it is only a race window.
                await TryWaitUntilAsync(() => logic.StopCount >= 1, TimeSpan.FromSeconds(5));

                logic.AllowStartToReturn();
                result = await startTask.WaitAsync(TimeSpan.FromSeconds(10));
            }
            finally
            {
                logic.AllowStartToReturn();
                try
                {
                    if (startTask != null)
                    {
                        await startTask.WaitAsync(TimeSpan.FromSeconds(10));
                    }
                }
                finally
                {
                    await core.Finish().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }

            Assert.That(result, Is.EqualTo(LogicStartResult.FailedToStart));
            Assert.That(logic.StopCount, Is.EqualTo(1));
            Assert.That(driverStopEvents.Value, Is.EqualTo(1));
        }

        [Test]
        public async Task ThreadBasedNonPeriodicDriver_FinishDoesNotCompleteWithInFlightStart()
        {
            var driver = new ThreadBasedNonPeriodicLogicMultiDriver(UtcNowDateTimeProvider.Instance);
            ILogicDriver<INonPeriodicLogicDriverCtl> core = driver;
            var logic = new BlockingStartNonPeriodicLogic();
            Task<LogicStartResult>? startTask = null;
            bool finishedWhileStartBlocked = false;
            bool stoppedWhenFinishCompleted = false;

            try
            {
                startTask = Task.Run(() => core.Start(logic));
                Assert.That(
                    logic.WaitForStartEntered(TimeSpan.FromSeconds(10)),
                    Is.True,
                    "Start did not enter LogicStarted in time.");

                Task finishTask = core.Finish();
                finishedWhileStartBlocked = finishTask.Wait(TimeSpan.FromSeconds(5));
                stoppedWhenFinishCompleted = logic.StopInvoked;

                logic.AllowStartToReturn();
                await startTask.WaitAsync(TimeSpan.FromSeconds(10));
                await finishTask.WaitAsync(TimeSpan.FromSeconds(10));
            }
            finally
            {
                logic.AllowStartToReturn();
                try
                {
                    if (startTask != null)
                    {
                        await startTask.WaitAsync(TimeSpan.FromSeconds(10));
                    }
                }
                finally
                {
                    await core.Finish().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }

            Assert.That(
                finishedWhileStartBlocked && !stoppedWhenFinishCompleted,
                Is.False,
                "Finish completed while an in-flight logic was still starting and not stopped.");
            Assert.That(logic.StopInvoked, Is.True);
            Assert.That(logic.StopCount, Is.EqualTo(1));
        }

        [Test]
        public void SingleJobLogicDriver_SynchronousFinishFailureStillForwardsStopAndReportsError()
        {
            var core = new ThrowingFinishCore();
            var driver = new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(core);
            var logic = new SemiPeriodicTestLogic();
            int stopEvents = 0;
            ILogic<ISemiPeriodicLogicDriverCtl>? forwardedLogic = null;
            Exception? reportedError = null;

            driver.LogicStopped += stopped =>
            {
                forwardedLogic = stopped;
                stopEvents++;
            };
            driver.ErrorStream += error => reportedError = error;

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            core.RaiseLogicStopped(logic);

            Assert.That(stopEvents, Is.EqualTo(1));
            Assert.That(forwardedLogic, Is.SameAs(logic));
            Assert.That(reportedError, Is.Not.Null);
            Exception reportedRoot = reportedError is AggregateException aggregate &&
                                     aggregate.InnerExceptions.Count == 1
                ? aggregate.InnerExceptions[0]
                : reportedError!;
            Assert.That(reportedRoot, Is.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void SingleJobLogicDriver_RejectsNullCore()
        {
            Assert.Throws<ArgumentNullException>(
                () => new SingleJobLogicDriver<ISemiPeriodicLogicDriverCtl>(null!));
        }

        private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed > timeout)
                {
                    Assert.Fail("Condition was not met within the timeout.");
                }
                await Task.Delay(5);
            }
        }

        private static async Task<bool> TryWaitUntilAsync(Func<bool> condition, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed >= timeout)
                {
                    return false;
                }
                await Task.Delay(5);
            }
            return true;
        }

        private sealed class StopThenFailPeriodicLogic : IPeriodicLogic
        {
            public int StopCount { get; private set; }

            public bool LogicStarted(IPeriodicLogicDriverCtl driver)
            {
                driver.Stop();
                return false;
            }

            public void LogicTick(IPeriodicLogicDriverCtl driver)
            {
            }

            public void LogicStopped()
            {
                StopCount++;
            }
        }

        private sealed class StopNowInTickPeriodicLogic : IPeriodicLogic
        {
            public bool StopInvoked { get; private set; }

            public bool LogicStarted(IPeriodicLogicDriverCtl driver)
            {
                return true;
            }

            public void LogicTick(IPeriodicLogicDriverCtl driver)
            {
                ((ManualPeriodicLogicDriver)driver).StopNow();
            }

            public void LogicStopped()
            {
                StopInvoked = true;
            }
        }

        private sealed class ForeignLogic<TLogicDriverCtl> : ILogic<TLogicDriverCtl>
            where TLogicDriverCtl : ILogicDriverCtl
        {
            public bool StartInvoked { get; private set; }

            public bool LogicStarted(TLogicDriverCtl driver)
            {
                StartInvoked = true;
                return true;
            }

            public void LogicStopped()
            {
            }
        }

        private sealed class SelfRequestingNonPeriodicLogic : INonPeriodicLogic
        {
            public volatile bool Run;
            public int TickInvoked;
            public bool StopInvoked { get; private set; }

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                driver.RequestInvocation();
                return true;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
                Interlocked.Increment(ref TickInvoked);
                if (Run)
                {
                    driver.RequestInvocation();
                }
                else
                {
                    driver.Stop();
                }
            }

            public void LogicStopped()
            {
                StopInvoked = true;
            }
        }

        private sealed class RequestDuringStartNonPeriodicLogic : INonPeriodicLogic
        {
            private readonly ManualResetEventSlim _tickObserved = new(false);
            public int TickInvoked;

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                driver.RequestInvocation();
                _tickObserved.Wait(TimeSpan.FromSeconds(5));
                return false;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
                Interlocked.Increment(ref TickInvoked);
                _tickObserved.Set();
            }

            public void LogicStopped()
            {
            }
        }

        private sealed class StopDuringStartNonPeriodicLogic : INonPeriodicLogic
        {
            private readonly ManualResetEventSlim _startEntered = new(false);
            private readonly ManualResetEventSlim _releaseStart = new(false);
            private int _stopCount;

            public int StopCount => Volatile.Read(ref _stopCount);
            public bool WaitForStartEntered(TimeSpan timeout) => _startEntered.Wait(timeout);

            public void AllowStartToReturn()
            {
                _releaseStart.Set();
            }

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                driver.Stop();
                _startEntered.Set();
                _releaseStart.Wait(TimeSpan.FromSeconds(30));
                return false;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
            }

            public void LogicStopped()
            {
                Interlocked.Increment(ref _stopCount);
            }
        }

        private sealed class BlockingStartNonPeriodicLogic : INonPeriodicLogic
        {
            private readonly ManualResetEventSlim _startEntered = new(false);
            private readonly ManualResetEventSlim _releaseStart = new(false);
            private int _stopCount;

            public int StopCount => Volatile.Read(ref _stopCount);
            public bool StopInvoked => StopCount > 0;
            public bool WaitForStartEntered(TimeSpan timeout) => _startEntered.Wait(timeout);

            public void AllowStartToReturn()
            {
                _releaseStart.Set();
            }

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                _startEntered.Set();
                _releaseStart.Wait(TimeSpan.FromSeconds(30));
                return true;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
            }

            public void LogicStopped()
            {
                Interlocked.Increment(ref _stopCount);
            }
        }

        private sealed class BlockingTickSemiPeriodicLogic : ISemiPeriodicLogic
        {
            private readonly TimeSpan _tickDelay;
            private readonly ManualResetEventSlim _tickEntered = new(false);
            private readonly ManualResetEventSlim _releaseTick = new(false);
            private volatile bool _stopInvoked;

            public BlockingTickSemiPeriodicLogic(TimeSpan tickDelay)
            {
                _tickDelay = tickDelay;
            }

            public bool StopInvoked => _stopInvoked;
            public bool WaitForTickEntered(TimeSpan timeout) => _tickEntered.Wait(timeout);

            public void AllowTickToReturn()
            {
                _releaseTick.Set();
            }

            public bool LogicStarted(ISemiPeriodicLogicDriverCtl driver)
            {
                return true;
            }

            public TimeSpan LogicTick(ISemiPeriodicLogicDriverCtl driver)
            {
                _tickEntered.Set();
                _releaseTick.Wait(TimeSpan.FromSeconds(30));
                return _tickDelay;
            }

            public void LogicStopped()
            {
                _stopInvoked = true;
            }
        }

        private sealed class TestCounter
        {
            private int _value;

            public int Value => Volatile.Read(ref _value);

            public void Increment()
            {
                Interlocked.Increment(ref _value);
            }
        }

        private sealed class ThrowingFinishCore : ILogicDriver<ISemiPeriodicLogicDriverCtl>
        {
            public event Action<ILogic<ISemiPeriodicLogicDriverCtl>>? LogicStopped;
            public event Action<Exception>? ErrorStream;

            public LogicStartResult Start(ILogic<ISemiPeriodicLogicDriverCtl> logic)
            {
                return LogicStartResult.Success;
            }

            public Task Finish()
            {
                throw new InvalidOperationException("finish failed");
            }

            public Task WaitForFinish()
            {
                return Task.CompletedTask;
            }

            public void RaiseLogicStopped(ILogic<ISemiPeriodicLogicDriverCtl> logic)
            {
                try
                {
                    LogicStopped?.Invoke(logic);
                }
                catch
                {
                }
            }

            public void RaiseError(Exception exception)
            {
                ErrorStream?.Invoke(exception);
            }
        }
    }
}
