using PennyMonster.Enums;
using PennyMonster.Models;

namespace PennyMonster_Test
{
    public class TabTests
    {
        [Fact]
        public void MarkAsOverdue_ShouldChangeStatus_WhenTabIsActive()
        {
            var tab = new Tab(TabStatus.Active, DateTime.UtcNow.AddDays(-1));
            tab.MarkAsOverdue();
            Assert.Equal(TabStatus.Overdue, tab.Status);
        }

        [Fact]
        public void MarkAsOverdue_ShouldNotChangeStatus_WhenTabIsAlreadyClosed()
        {
            var tab = new Tab(TabStatus.Closed, DateTime.UtcNow.AddDays(-10));
            tab.MarkAsOverdue();
            Assert.Equal(TabStatus.Closed, tab.Status);
        }

        [Fact]
        public void ApplyPayment_ShouldDecreaseBalance_WhenAmountIsPositive()
        {
            var tab = new Tab(Guid.NewGuid(), "Vacation", 500m, DateTime.UtcNow.AddMonths(1));

            tab.ApplyPayment(100m);

            Assert.Equal(400m, tab.OutstandingBalance);
            Assert.Equal(TabStatus.Active, tab.Status);
            Assert.Null(tab.TargetReachedDate);
        }

        [Fact]
        public void ApplyPayment_ShouldCloseTab_WhenBalanceReachesZero()
        {
            var tab = new Tab(Guid.NewGuid(), "Car Loan", 1000m, DateTime.UtcNow.AddMonths(1));

            tab.ApplyPayment(1000m);

            Assert.Equal(0m, tab.OutstandingBalance);
            Assert.Equal(TabStatus.Closed, tab.Status);
            Assert.NotNull(tab.TargetReachedDate);
        }

        [Fact]
        public void ApplyPayment_ShouldThrowException_WhenTabIsFrozen()
        {
            var tab = new Tab(Guid.NewGuid(), "Frozen Loan", 500m, DateTime.UtcNow.AddMonths(1));
            tab.Freeze();

            var exception = Assert.Throws<InvalidOperationException>(() => tab.ApplyPayment(50m));

            Assert.Equal("Cannot apply payment to a Frozen tab.", exception.Message);
        }

        [Fact]
        public void Cancel_ShouldThrowException_WhenTabIsAlreadyClosed()
        {
            var tab = new Tab(Guid.NewGuid(), "Paid Off Loan", 100m, DateTime.UtcNow.AddMonths(1));
            tab.ApplyPayment(100m);

            var exception = Assert.Throws<InvalidOperationException>(() => tab.Cancel());
            Assert.Equal("Cannot cancel a loan that is already paid off.", exception.Message);
        }

        [Fact]
        public void RevertPayment_ShouldReopenTab_WhenClosedTabGetsPaymentReversed()
        {
            var tab = new Tab(Guid.NewGuid(), "Mistake Loan", 100m, DateTime.UtcNow.AddMonths(1));
            tab.ApplyPayment(100m);

            tab.RevertPayment(100m);

            Assert.Equal(100m, tab.OutstandingBalance);
            Assert.Equal(TabStatus.Active, tab.Status);
            Assert.Null(tab.TargetReachedDate);
        }

        [Fact]
        public void AdjustInitialAmount_ShouldScaleOutstandingBalanceCorrectly()
        {
            var tab = new Tab(Guid.NewGuid(), "Renovation", 1000m, DateTime.UtcNow.AddMonths(1));
            tab.ApplyPayment(200m);

            tab.AdjustInitialAmount(1500m);

            Assert.Equal(1500m, tab.InitialAmount);
            Assert.Equal(1300m, tab.OutstandingBalance);
        }

        [Fact]
        public void UpdatePayment_ShouldAdjustOutstandingBalanceCorrectly()
        {
            var tab = new Tab(Guid.NewGuid(), "Car Loan", 1000m, DateTime.UtcNow.AddMonths(1));
            tab.ApplyPayment(100m); 

            tab.UpdatePayment(oldAmount: 100m, newAmount: 150m);


            Assert.Equal(850m, tab.OutstandingBalance);
        }

        [Fact]
        public void Freeze_ShouldChangeStatusToFrozen_WhenTabIsActive()
        {
            var tab = new Tab(Guid.NewGuid(), "Active Loan", 100m, DateTime.UtcNow.AddMonths(1));
            tab.Freeze();
            Assert.Equal(TabStatus.Frozen, tab.Status);
        }

        [Fact]
        public void Cancel_ShouldChangeStatusToCancelled_WhenTabIsActive()
        {
            var tab = new Tab(Guid.NewGuid(), "Active Loan", 100m, DateTime.UtcNow.AddMonths(1));
            tab.Cancel();
            Assert.Equal(TabStatus.Cancelled, tab.Status);
        }

        [Fact]
        public void Reactivate_ShouldChangeStatusToActive_WhenTabIsFrozen()
        {
            var tab = new Tab(Guid.NewGuid(), "Frozen Loan", 100m, DateTime.UtcNow.AddMonths(1));
            tab.Freeze();

            tab.Reactivate();

            Assert.Equal(TabStatus.Active, tab.Status);
        }

        [Fact]
        public void EvaluateTimeBasedStatus_ShouldMarkOverdue_When1DayPastDueDate()
        {
            var dueDate = new DateTime(2024, 1, 1);
            var tab = new Tab(Guid.NewGuid(), "Late Loan", 100m, dueDate);

            tab.EvaluateTimeBasedStatus(new DateTime(2024, 1, 2));

            Assert.Equal(TabStatus.Overdue, tab.Status);
        }

        [Fact]
        public void EvaluateTimeBasedStatus_ShouldMarkDefaulted_WhenMoreThan6MonthsPastDueDate()
        {
            var dueDate = new DateTime(2024, 1, 1);
            var tab = new Tab(Guid.NewGuid(), "Very Late Loan", 100m, dueDate);

            tab.EvaluateTimeBasedStatus(new DateTime(2024, 8, 1));

            Assert.Equal(TabStatus.Defaulted, tab.Status);
        }

        [Fact]
        public void EvaluateTimeBasedStatus_ShouldIgnoreTime_WhenTabIsFrozen()
        {
            var dueDate = new DateTime(2024, 1, 1);
            var tab = new Tab(Guid.NewGuid(), "Frozen Loan", 100m, dueDate);
            tab.Freeze();

            tab.EvaluateTimeBasedStatus(new DateTime(2029, 1, 1));

            Assert.Equal(TabStatus.Frozen, tab.Status);
        }
    }
}