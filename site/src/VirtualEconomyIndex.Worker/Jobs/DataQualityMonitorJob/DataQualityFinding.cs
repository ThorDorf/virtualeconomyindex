using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>One thing a check noticed: which check, about what, how serious, in words and as a number.</summary>
/// <param name="CheckName">The <see cref="IDataQualityCheck.CheckName"/> that found it.</param>
/// <param name="Subject">What it is about: a connector, a marketplace, a job or the whole site.</param>
/// <param name="Severity"><see cref="LogLevel.Warning"/> or <see cref="LogLevel.Critical"/>.</param>
/// <param name="Message">A sentence for the log.</param>
/// <param name="MeasuredValue">The measured value that crossed the threshold (intervals, percent or a count).</param>
public sealed record DataQualityFinding(string CheckName, string Subject, LogLevel Severity, string Message, decimal MeasuredValue);
