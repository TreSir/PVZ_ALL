using NUnit.Framework;
using EventBus;

namespace Tests.EditMode
{
    public struct TestEvent : IEvent
    {
        public int Value;
    }

    public struct OtherEvent : IEvent { }

    public class EventBusTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.EventBus.Clear();
        }

        [Test]
        public void SubscribeAndPublish_HandlerReceivesEvent()
        {
            int received = 0;
            EventBus.EventBus.Subscribe<TestEvent>(e => received = e.Value);
            EventBus.EventBus.Publish(new TestEvent { Value = 42 });
            Assert.AreEqual(42, received);
        }

        [Test]
        public void Publish_WithoutSubscriber_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => EventBus.EventBus.Publish(new TestEvent { Value = 1 }));
        }

        [Test]
        public void Unsubscribe_HandlerNoLongerCalled()
        {
            int callCount = 0;
            System.Action<TestEvent> handler = _ => callCount++;
            EventBus.EventBus.Subscribe(handler);
            EventBus.EventBus.Unsubscribe(handler);
            EventBus.EventBus.Publish(new TestEvent());
            Assert.AreEqual(0, callCount);
        }

        [Test]
        public void MultipleSubscribers_AllCalled()
        {
            int a = 0, b = 0;
            EventBus.EventBus.Subscribe<TestEvent>(_ => a = 1);
            EventBus.EventBus.Subscribe<TestEvent>(_ => b = 2);
            EventBus.EventBus.Publish(new TestEvent());
            Assert.AreEqual(1, a);
            Assert.AreEqual(2, b);
        }

        [Test]
        public void Priority_HigherCalledFirst()
        {
            var order = new System.Collections.Generic.List<int>();
            EventBus.EventBus.Subscribe<TestEvent>(_ => order.Add(2), priority: 0);
            EventBus.EventBus.Subscribe<TestEvent>(_ => order.Add(1), priority: 10);
            EventBus.EventBus.Publish(new TestEvent());
            Assert.AreEqual(1, order[0]);
            Assert.AreEqual(2, order[1]);
        }

        [Test]
        public void DifferentEventTypes_AreIsolated()
        {
            int testCount = 0, otherCount = 0;
            EventBus.EventBus.Subscribe<TestEvent>(_ => testCount++);
            EventBus.EventBus.Subscribe<OtherEvent>(_ => otherCount++);
            EventBus.EventBus.Publish(new OtherEvent());
            Assert.AreEqual(0, testCount);
            Assert.AreEqual(1, otherCount);
        }

        [Test]
        public void HasHandler_ReturnsCorrectly()
        {
            Assert.IsFalse(EventBus.EventBus.HasHandler<TestEvent>());
            EventBus.EventBus.Subscribe<TestEvent>(_ => { });
            Assert.IsTrue(EventBus.EventBus.HasHandler<TestEvent>());
        }

        [Test]
        public void Clear_RemovesAllHandlers()
        {
            EventBus.EventBus.Subscribe<TestEvent>(_ => { });
            EventBus.EventBus.Subscribe<OtherEvent>(_ => { });
            EventBus.EventBus.Clear();
            Assert.IsFalse(EventBus.EventBus.HasHandler<TestEvent>());
            Assert.IsFalse(EventBus.EventBus.HasHandler<OtherEvent>());
        }
    }
}
