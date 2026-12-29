using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class BindingsTests
{
    [Fact]
    public void ChangerEchangeEtSeSauvegarde()
    {
        var keys = new Bindings();
        keys.Set(Act.Bag, 'W');
        Assert.Equal('W', keys[Act.Bag]);
        Assert.Equal('E', keys[Act.Forward]);
        keys.Set(Act.Map, '1');
        Assert.Equal('M', keys[Act.Map]);

        var path = Path.GetTempFileName();
        try
        {
            new Settings(Keys: keys.Save()).Save(path);
            var back = Bindings.Load(Settings.Load(path).Keys);
            foreach (var act in Enum.GetValues<Act>()) Assert.Equal(keys[act], back[act]);
        }
        finally { File.Delete(path); }
        Assert.Empty(new Bindings().Save());
    }
}
