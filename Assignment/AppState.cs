namespace MUDBLAZORSPRINT2.Assignment;

public class AppState
{
    // This holds the data globally for the app session
    public IEnumerable<ColumnData> EmployeeData { get; set; } = Enumerable.Empty<ColumnData>();
}