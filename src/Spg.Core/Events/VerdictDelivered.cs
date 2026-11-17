using Spg.Core.Judgment;
using Spg.Core.Runs;

namespace Spg.Core.Events;

/// <summary>The run has been judged. The presentation layer shows the Verdict screen when it sees this.</summary>
public sealed record VerdictDelivered(long Tick, Verdict Verdict, RunSummary Summary) : IDomainEvent;
