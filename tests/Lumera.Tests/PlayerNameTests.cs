using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class PlayerNameTests
{
    [Fact]
    public void LeNomDeVeilleurEstGarde()
    {
        var path = Path.GetTempFileName();
        try
        {
            new Settings(Name: "Nova").Save(path);
            Assert.Equal("Nova", Settings.Load(path).Name);
            File.WriteAllText(path, "{}");
            Assert.Equal(Settings.DefaultName, Settings.Load(path).Name);
            new Settings(Name: new string('a', 80)).Save(path);
            Assert.Equal(Settings.MaxName, Settings.Load(path).Name.Length);
        }
        finally { File.Delete(path); }
    }
}
