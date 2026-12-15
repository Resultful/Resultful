namespace Resultful.Examples;

// What the quote routes record as a side effect: ShopApp feeds it with one Tee (successes) and one TeeError (rejections).

public sealed record QuoteSnapshot(int Quoted, int Rejected, decimal RollingAverage);

/// <summary>Successful quotes so far and the average total of the last <see cref="Window"/> of them, and rejected quotes.</summary>
public sealed class QuoteStats
{
    public const int Window = 3;

    private readonly Lock _lock = new();
    private readonly Queue<decimal> _recent = new();
    private int _quoted;
    private int _rejected;

    public void Record(decimal total)
    {
        lock (_lock)
        {
            _quoted++;
            _recent.Enqueue(total);
            if (_recent.Count > Window) _recent.Dequeue();
        }
    }

    public void Reject()
    {
        lock (_lock)
            _rejected++;
    }

    public QuoteSnapshot Snapshot()
    {
        lock (_lock)
            return new QuoteSnapshot(_quoted, _rejected, _recent.Count == 0 ? 0m : decimal.Round(_recent.Average(), 2));
    }
}
