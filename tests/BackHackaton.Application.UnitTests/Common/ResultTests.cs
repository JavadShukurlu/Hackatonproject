using BackHackaton.Application.Common.Models;

namespace BackHackaton.Application.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_ShouldReturnSuccessResultWithData()
    {
        var result = Result<string>.Success("hello");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be("hello");
        result.StatusCode.Should().Be(200);
        result.Error.Should().BeNull();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Success_WithCustomStatusCode_ShouldUseProvidedCode()
    {
        var result = Result<int>.Success(1, 201);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
    }

    [Fact]
    public void Failure_WithSingleError_ShouldPopulateErrorAndErrors()
    {
        var result = Result<string>.Failure("bad");

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("bad");
        result.Errors.Should().ContainSingle().Which.Should().Be("bad");
        result.StatusCode.Should().Be(400);
    }

    [Fact]
    public void Failure_WithErrorList_ShouldPopulateAllErrors()
    {
        var errors = new List<string> { "a", "b", "c" };

        var result = Result<string>.Failure(errors);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("a");
        result.Errors.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public void NotFound_ShouldReturn404()
    {
        var result = Result<string>.NotFound();

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
    }

    [Fact]
    public void Unauthorized_ShouldReturn401()
    {
        var result = Result<string>.Unauthorized();

        result.StatusCode.Should().Be(401);
    }

    [Fact]
    public void Forbidden_ShouldReturn403()
    {
        var result = Result<string>.Forbidden();

        result.StatusCode.Should().Be(403);
    }

    [Fact]
    public void NonGeneric_Success_ShouldReturnSuccess()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
    }

    [Fact]
    public void NonGeneric_Failure_ShouldReturnFailure()
    {
        var result = Result.Failure("oops");

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("oops");
        result.Errors.Should().ContainSingle().Which.Should().Be("oops");
    }
}
