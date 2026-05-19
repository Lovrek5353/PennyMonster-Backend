using PennyMonster.Enums;
using PennyMonster.Models;
using Xunit;

namespace PennyMonsterTest
{
    public class SavingPocketTests
    {
        private DateTime FutureDate => DateTime.UtcNow.AddMonths(1);


        [Fact]
        public void ApplyPayment_ShouldIncreaseBalance_WhenPocketIsActive()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "New Laptop", 2000m, FutureDate);

            pocket.ApplyPayment(500m);

            Assert.Equal(500m, pocket.CurrentBalance);
            Assert.Equal(SavingPocketStatus.Active, pocket.SavingPocketStatus);
            Assert.Null(pocket.TargetReachedDate);
        }

        [Fact]
        public void ApplyPayment_ShouldMarkCompleted_WhenTargetIsReached()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Vacation", 1000m, FutureDate);

            pocket.ApplyPayment(1000m);

            Assert.Equal(1000m, pocket.CurrentBalance);
            Assert.Equal(SavingPocketStatus.Completed, pocket.SavingPocketStatus);
            Assert.NotNull(pocket.TargetReachedDate);
        }

        [Fact]
        public void UpdateTargetAmount_ShouldMarkCompleted_IfNewTargetIsAlreadyMet()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Emergency Fund", 5000m, FutureDate);
            pocket.ApplyPayment(3000m);

            pocket.UpdateTargetAmount(3000m);

            Assert.Equal(3000m, pocket.TargetAmount);
            Assert.Equal(SavingPocketStatus.Completed, pocket.SavingPocketStatus);
        }

        [Fact]
        public void RevertPayment_ShouldDecreaseBalance()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Phone", 1000m, FutureDate);
            pocket.ApplyPayment(400m);

            pocket.RevertPayment(100m);

            Assert.Equal(300m, pocket.CurrentBalance);
            Assert.Equal(SavingPocketStatus.Active, pocket.SavingPocketStatus);
        }

        [Fact]
        public void Pause_ShouldChangeStatusToPaused_WhenActive()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Car", 5000m, FutureDate);

            pocket.Pause();

            Assert.Equal(SavingPocketStatus.Paused, pocket.SavingPocketStatus);
        }

        [Fact]
        public void Resume_ShouldChangeStatusToActive_WhenPaused()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Car", 5000m, FutureDate);
            pocket.Pause();

            pocket.Resume();

            Assert.Equal(SavingPocketStatus.Active, pocket.SavingPocketStatus);
        }

        [Fact]
        public void Cancel_ShouldChangeStatusToCancelled_WhenActive()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Car", 5000m, FutureDate);

            pocket.Cancel();

            Assert.Equal(SavingPocketStatus.Cancelled, pocket.SavingPocketStatus);
        }


        [Fact]
        public void ApplyPayment_ShouldThrowException_WhenPocketIsPaused()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Paused Goal", 1000m, FutureDate);
            pocket.Pause();

            var exception = Assert.Throws<InvalidOperationException>(() => pocket.ApplyPayment(100m));
            Assert.Equal("Cannot apply payment to a non-active saving pocket.", exception.Message);
        }

        [Fact]
        public void Cancel_ShouldThrowException_WhenPocketIsAlreadyPaused()
        {
            var pocket = new SavingPocket(Guid.NewGuid(), "Paused Goal", 1000m, FutureDate);
            pocket.Pause();

            var exception = Assert.Throws<InvalidOperationException>(() => pocket.Cancel());
            Assert.Equal("Only active saving pockets can be cancelled.", exception.Message);
        }


        [Fact]
        public void EvaluateTimeBasedStatus_ShouldMarkOverdue_WhenPastTargetDate()
        {
            var pastDate = new DateTime(2024, 1, 1);
            var pocket = new SavingPocket(Guid.NewGuid(), "Late Goal", 1000m, pastDate);

            pocket.EvaluateTimeBasedStatus(new DateTime(2024, 1, 2));

            Assert.Equal(SavingPocketStatus.Overdue, pocket.SavingPocketStatus);
        }
    }
}