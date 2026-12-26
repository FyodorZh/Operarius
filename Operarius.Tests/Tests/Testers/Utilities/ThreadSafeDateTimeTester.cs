using System.Collections.Concurrent;

namespace Operarius.Tests
{
    public class ThreadSafeDateTimeTester
    {
        [Test]
        public void StoresAndReturnsTime()
        {
            var clock = new ThreadSafeDateTime();
            Assert.That(clock.Now, Is.EqualTo(DateTime.MinValue));

            var value = new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc);
            clock.Time = value;

            Assert.That(clock.Time, Is.EqualTo(value));
            Assert.That(clock.Now, Is.EqualTo(value));
        }

        [Test]
        public void ConcurrentReadsAndWrites_ReturnOnlyWrittenValues()
        {
            var first = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var second = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var clock = new ThreadSafeDateTime(first);
            var invalidReads = new ConcurrentQueue<DateTime>();

            Parallel.For(0, 500, i =>
            {
                if (i % 3 == 0)
                {
                    clock.Time = i % 2 == 0 ? first : second;
                }
                else
                {
                    DateTime now = clock.Now;
                    if (now != first && now != second)
                    {
                        invalidReads.Enqueue(now);
                    }
                }
            });

            Assert.That(invalidReads, Is.Empty);
        }
    }
}
