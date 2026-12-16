namespace ContributionSystem.Api.Services;

public static class DateMath
{
    // Completed years between two dates
    public static int WholeYearsBetween(DateOnly start, DateOnly end)
    {
        if (end <= start) return 0;
        var years = end.Year - start.Year;
        if (start.AddYears(years) > end) years--;
        return years;
    }
}