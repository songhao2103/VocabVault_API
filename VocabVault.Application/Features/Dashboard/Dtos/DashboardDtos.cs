namespace VocabVault.Application.Features.Dashboard.Dtos;

/// <param name="NewWords">Số từ được thêm trong 7 ngày gần nhất, gồm cả từ đã thuộc.</param>
public sealed record DashboardStatsDto(int TotalWords, int UnlearnedWords, int NewWords);
