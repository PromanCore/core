using FluentAssertions;
using ProMan.Domain.Common;

namespace ProMan.Domain.Tests.Common;

public class BaseEntityTests
{
    private class TestEntity : BaseEntity;

    [Fact]
    public void NewEntity_ShouldHaveDefaultGuid()
    {
        var entity = new TestEntity();

        entity.Id.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Entity_ShouldImplementIAuditableEntity()
    {
        var entity = new TestEntity();

        entity.Should().BeAssignableTo<IAuditableEntity>();
    }

    [Fact]
    public void Entity_ShouldAllowSettingProperties()
    {
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var entity = new TestEntity
        {
            Id = id,
            CreatedAt = now,
            UpdatedAt = now
        };

        entity.Id.Should().Be(id);
        entity.CreatedAt.Should().Be(now);
        entity.UpdatedAt.Should().Be(now);
    }
}
