using System.Linq;
using KommstHierNichtRein.Core.Cards;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class BouncerTests
{
    private static readonly CardDefinition NoAnimals = new()
    {
        Id = "ban.animals", Kind = RuleKind.Ban, Check = RuleCheck.Tags, MatchTags = ["tier"],
    };
    private static readonly CardDefinition NoDu = new()
    {
        Id = "ban.du", Kind = RuleKind.Ban, Check = RuleCheck.Group, Excludes = ["club.seniors_tea"],
    };
    private static readonly CardDefinition MustAnimal = new()
    {
        Id = "must.animal", Kind = RuleKind.Must, Check = RuleCheck.Tags, MatchTags = ["tier"], Excludes = ["ban.animals"],
    };
    private static readonly CardDefinition MustHat = new()
    {
        Id = "must.hat", Kind = RuleKind.Must, Check = RuleCheck.Tags, MatchTags = ["hut"],
    };

    private static CardDefinition Role(params string[] tags) => new() { Id = "role.x", Tags = tags };

    [Fact]
    public void AllOrders_SchliesstWidersprueche_Aus()
    {
        var orders = Bouncer.AllOrders([NoAnimals, NoDu, MustAnimal, MustHat]).Select(o => $"{o.Ban.Id}+{o.Must.Id}").ToList();

        Assert.Equal(["ban.animals+must.hat", "ban.du+must.animal", "ban.du+must.hat"], orders);
    }

    [Fact]
    public void AllOrders_ClubAusschluss_Greift()
    {
        Assert.DoesNotContain(Bouncer.AllOrders([NoDu, MustHat], "club.seniors_tea"), o => o.Ban == NoDu);
    }

    [Fact]
    public void BreaksTagRule_TierTrotzBann_Verstoss()
    {
        var penguin = Role("tier");
        var order = new BouncerOrder(NoAnimals, MustHat);

        Assert.True(Bouncer.BreaksTagRule(order, [penguin, Role()], [penguin]));
    }

    [Fact]
    public void BreaksTagRule_HutInSchlangeAberNichtEingelassen_Verstoss()
    {
        var hat = Role("hut");
        var order = new BouncerOrder(NoAnimals, MustHat);

        Assert.True(Bouncer.BreaksTagRule(order, [hat, Role()], [Role()]));
    }

    [Fact]
    public void BreaksTagRule_KeinHutInSchlange_PflichtGiltAlsErfuellt()
    {
        var plain = Role();
        var order = new BouncerOrder(NoAnimals, MustHat);

        Assert.False(Bouncer.BreaksTagRule(order, [plain, Role()], [plain]));
    }
}
