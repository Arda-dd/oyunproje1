using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class RecipeProgressTests
    {
        [Test]
        public void Salad_ProgressFollowsMilestoneItems()
        {
            Recipe salad = RecipeBook.Salad;
            Assert.AreEqual(0, RecipeProgress.CompletedSteps(salad, new[] { ItemType.None }));
            Assert.AreEqual(1, RecipeProgress.CompletedSteps(salad, new[] { ItemType.Tomato }));
            Assert.AreEqual(2, RecipeProgress.CompletedSteps(salad, new[] { ItemType.None, ItemType.ChoppedTomato }));
            Assert.AreEqual(3, RecipeProgress.CompletedSteps(salad, new[] { ItemType.Salad }));
            Assert.AreEqual(StepKind.Deliver, RecipeProgress.NextStep(salad, new[] { ItemType.Salad }).Kind);
            Assert.AreEqual(0.75f, RecipeProgress.Normalized(salad, new[] { ItemType.Salad }), 1e-6f);
        }

        [Test]
        public void Progress_UsesFurthestItem_AndIgnoresUnrelatedItems()
        {
            Recipe salad = RecipeBook.Salad;
            Assert.AreEqual(2, RecipeProgress.CompletedSteps(salad,
                new[] { ItemType.Tomato, ItemType.Potato, ItemType.ChoppedTomato, ItemType.Soup }));
        }

        [Test]
        public void Soup_PotContentsCountAsProgress_BurntResets()
        {
            Recipe soup = RecipeBook.Soup;
            Assert.AreEqual(1, RecipeProgress.CompletedSteps(soup, new[] { ItemType.Potato }));
            Assert.AreEqual(2, RecipeProgress.CompletedSteps(soup, new[] { ItemType.CookingSoup }));
            Assert.AreEqual(3, RecipeProgress.CompletedSteps(soup, new[] { ItemType.Soup }));
            Assert.AreEqual(0, RecipeProgress.CompletedSteps(soup, new[] { ItemType.BurntSoup }));
        }

        [Test]
        public void FinalItem_IsTheDeliveredDish()
        {
            Assert.AreEqual(ItemType.Salad, RecipeBook.Salad.FinalItem);
            Assert.AreEqual(ItemType.Soup, RecipeBook.Soup.FinalItem);
        }
    }

    public class CookingPotTests
    {
        [Test]
        public void Pot_CooksThenBurns_FiringEventsOnce()
        {
            var pot = new CookingPot(cookDuration: 6f, burnDelay: 4f);
            int cooked = 0, burned = 0;
            pot.Cooked += () => cooked++;
            pot.Burned += () => burned++;

            Assert.IsFalse(pot.TryAdd(ItemType.Tomato));
            Assert.IsTrue(pot.TryAdd(ItemType.Potato));
            Assert.AreEqual(ItemType.CookingSoup, pot.Contents);
            Assert.AreEqual(10f, pot.TimeUntilBurn, 1e-4f);

            pot.Tick(5.9f);
            Assert.AreEqual(PotState.Cooking, pot.State);
            pot.Tick(0.2f);
            Assert.AreEqual(PotState.Cooked, pot.State);
            Assert.AreEqual(3.9f, pot.TimeUntilBurn, 1e-4f);

            pot.Tick(4f);
            Assert.AreEqual(PotState.Burnt, pot.State);
            Assert.AreEqual(ItemType.BurntSoup, pot.Contents);
            pot.Tick(100f);
            Assert.AreEqual(1, cooked);
            Assert.AreEqual(1, burned);
        }

        [Test]
        public void TakingSoupInTime_EmptiesPot_AndPreventsBurning()
        {
            var pot = new CookingPot(2f, 2f);
            int burned = 0;
            pot.Burned += () => burned++;
            pot.TryAdd(ItemType.Potato);
            pot.Tick(2.5f);
            Assert.IsTrue(pot.TryTakeSoup());
            Assert.AreEqual(PotState.Empty, pot.State);
            pot.Tick(10f);
            Assert.AreEqual(0, burned);
        }

        [Test]
        public void PausedTick_DoesNotAdvance()
        {
            var pot = new CookingPot(1f, 1f);
            pot.TryAdd(ItemType.Potato);
            for (int i = 0; i < 100; i++) pot.Tick(0f);
            Assert.AreEqual(PotState.Cooking, pot.State);
            Assert.AreEqual(0f, pot.CookProgress);
        }
    }

    public class RoundLogicTests
    {
        [Test]
        public void RoundClock_EndsExactlyOnce()
        {
            var clock = new RoundClock(150f);
            int ends = 0;
            for (int i = 0; i < 200; i++) if (clock.Tick(1f)) ends++;
            Assert.AreEqual(1, ends);
            Assert.IsTrue(clock.IsOver);
            Assert.AreEqual(0f, clock.Remaining);
        }

        [Test]
        public void RoundClock_ZeroDelta_DoesNotAdvance()
        {
            var clock = new RoundClock(150f);
            clock.Tick(0f);
            Assert.AreEqual(150f, clock.Remaining);
        }

        [Test]
        public void OrderQueues_WithSameSeed_GiveSameSequence()
        {
            var a = new OrderQueue(1234, RecipeBook.All);
            var b = new OrderQueue(1234, RecipeBook.All);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreSame(a.Current, b.Current);
                Assert.AreSame(a.Peek(1), b.Peek(1));
                a.Advance();
                b.Advance();
            }
            Assert.AreEqual(20, a.CompletedCount);
        }

        [Test]
        public void Peek_DoesNotChangeCurrent()
        {
            var queue = new OrderQueue(7, RecipeBook.All);
            Recipe first = queue.Current;
            Recipe second = queue.Peek(1);
            queue.Peek(5);
            Assert.AreSame(first, queue.Current);
            queue.Advance();
            Assert.AreSame(second, queue.Current);
        }

        [Test]
        public void ScoreBoard_TracksLeaderAndDraw()
        {
            var scores = new ScoreBoard();
            Assert.IsNull(scores.Leader);
            scores.Add(ChefSide.Opponent, 15);
            Assert.AreEqual(ChefSide.Opponent, scores.Leader);
            scores.Add(ChefSide.Player, 20);
            Assert.AreEqual(ChefSide.Player, scores.Leader);
            Assert.AreEqual(20, scores.Get(ChefSide.Player));
        }
    }
}
