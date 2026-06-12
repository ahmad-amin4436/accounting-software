namespace accounting_software.Models.ViewModels;

/// <summary>Model for the reusable KPI card partial (_KpiCard.cshtml).</summary>
public class KpiCardModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Icon { get; set; } = "bi-cash-stack";
    /// <summary>One of: accent (default), success, warning, danger, indigo.</summary>
    public string Accent { get; set; } = "accent";
    public decimal? ChangePercent { get; set; }
    public string? FootNote { get; set; }
    public int AnimationDelay { get; set; }
}

/// <summary>Model for the reusable educational panel (_EduPanel.cshtml).</summary>
public class EduPanelModel
{
    public string WhatThisMeans { get; set; } = string.Empty;
    public string WhyItMatters { get; set; } = string.Empty;
    public string FinancialImpact { get; set; } = string.Empty;
    public string? LearnMore { get; set; }
    public string Title { get; set; } = "Understanding this screen";
}
