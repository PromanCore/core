using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ProMan.Infrastructure.Persistence;
using ProMan.Infrastructure.Persistence.Context;

namespace ProMan.Infrastructure.Tests.Persistence;

public class UnitOfWorkTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UnitOfWork _unitOfWork;

    public UnitOfWorkTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _unitOfWork = new UnitOfWork(_context);
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldReturnZero_WhenNoChanges()
    {
        var result = await _unitOfWork.SaveChangesAsync();

        result.Should().Be(0);
    }

    public void Dispose()
    {
        _unitOfWork.Dispose();
    }
}
