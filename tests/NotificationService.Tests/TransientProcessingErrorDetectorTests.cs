using Microsoft.EntityFrameworkCore;
using NotificationService.Messaging;
using Npgsql;

namespace NotificationService.Tests;

public sealed class TransientProcessingErrorDetectorTests
{
    // TE01
    [Fact]
    public void TimeoutException_IsTransient()
    {
        var exception = new TimeoutException();

        Assert.True(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE02
    [Fact]
    public void TransientNpgsqlException_IsTransient()
    {
        var exception = new NpgsqlException(
            "Temporary database failure.",
            new TimeoutException());

        Assert.True(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE03
    [Fact]
    public void WrappedTransientException_IsTransient()
    {
        var exception = new InvalidOperationException(
            "Wrapped database failure.",
            new NpgsqlException(
                "Temporary database failure.",
                new TimeoutException()));

        Assert.True(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE04
    [Fact]
    public void DbUpdateException_WithTransientInnerException_IsTransient()
    {
        var exception = new DbUpdateException(
            "Database update failed.",
            new NpgsqlException(
                "Temporary database failure.",
                new TimeoutException()));

        Assert.True(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE05
    [Fact]
    public void PermanentPostgresException_IsNotTransient()
    {
        var exception = new PostgresException(
            "Constraint violation.",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.UniqueViolation);

        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE06
    [Fact]
    public void WrappedPermanentPostgresException_IsNotTransient()
    {
        var exception = new DbUpdateException(
            "Database update failed.",
            new PostgresException(
                "Constraint violation.",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.CheckViolation));

        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE07
    [Fact]
    public void ArgumentException_IsNotTransient()
    {
        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(new ArgumentException()));
    }

    // TE08
    [Fact]
    public void OperationCanceledException_IsNotTransient()
    {
        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(new OperationCanceledException()));
    }

    // TE09
    [Fact]
    public void WrappedCancellation_IsNotTransient()
    {
        var exception = new InvalidOperationException(
            "Wrapped cancellation.",
            new OperationCanceledException());

        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE10
    [Fact]
    public void WrappedTimeoutException_IsTransient()
    {
        var exception = new InvalidOperationException(
            "Wrapped failure.",
            new TimeoutException());

        Assert.True(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE11
    [Fact]
    public void NonTransientNpgsqlException_IsNotTransient()
    {
        var exception = new NpgsqlException(
            "Permanent database failure.");

        Assert.False(
            TransientProcessingErrorDetector
                .IsTransient(exception));
    }

    // TE12
    [Fact]
    public void NullException_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => TransientProcessingErrorDetector
                .IsTransient(null!));
    }
}