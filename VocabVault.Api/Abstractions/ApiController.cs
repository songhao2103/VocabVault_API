using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Api.Extensions;
using VocabVault.Domain.Common.Results;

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
            return this.ToActionResult(result);
        }
    }
}
