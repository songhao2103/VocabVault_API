using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Common.Result;

namespace VocabVault_API.Abstractions
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public abstract class ApiController : ControllerBase
    {
        protected readonly IMediator _mediator;

        protected ApiController(IMediator mediator)
        {
            _mediator = mediator;
        }

        protected IActionResult FromResult<T>(Result<T> result)
        {
            return result.StatusCode switch
            {
                StatusCodes.Status204NoContent => NoContent(),
                StatusCodes.Status201Created => CreatedAtAction(null, result),
                _ => StatusCode(result.StatusCode, result)
            };
        }
    }
}
