using EContract_blockChain_demo.Services;

var reader = new OpenTimestampsProofReader();

var cases = new[]
{
    new
    {
        Name = "first",
        OtsPath = Path.GetFullPath(Path.Combine("ots_data_extract", "first", "after_anchoring.ots")),
        OriginalPath = Path.GetFullPath(Path.Combine("ots_data_extract", "first", "m.txt"))
    },
    new
    {
        Name = "second",
        OtsPath = Path.GetFullPath(Path.Combine("ots_data_extract", "second", "after_anchoring.ots")),
        OriginalPath = Path.GetFullPath(Path.Combine("ots_data_extract", "second", "m3.txt"))
    }
};

foreach (var item in cases)
{
    var result = reader.Extract(File.ReadAllBytes(item.OtsPath), File.ReadAllBytes(item.OriginalPath));
    Console.WriteLine(item.Name);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result));
}
