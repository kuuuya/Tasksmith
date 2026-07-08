using Tasksmith.Application.Tasks;
using Tasksmith.Domain.Tasks;
using FluentValidation.TestHelper;

namespace Tasksmith.UnitTests.Application;

public class CreateTaskRequestValidatorTests
{
    private readonly CreateTaskRequestValidator _validator = new();

    [Fact]
    public void Validate_有効なリクエスト_エラーなし()
    {
        var request = new CreateTaskRequest("タイトル", "説明", DateTimeOffset.UtcNow);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_タイトルが空_エラーになる(string? title)
    {
        var request = new CreateTaskRequest(title!, null, null);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Validate_タイトルが上限超過_エラーになる()
    {
        var request = new CreateTaskRequest(new string('a', TaskItem.TitleMaxLength + 1), null, null);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Validate_説明が上限超過_エラーになる()
    {
        var request = new CreateTaskRequest("タイトル", new string('a', TaskItem.DescriptionMaxLength + 1), null);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Description);
    }
}
