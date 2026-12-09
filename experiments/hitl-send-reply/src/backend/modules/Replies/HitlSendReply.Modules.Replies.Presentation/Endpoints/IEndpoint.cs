using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Replies.Presentation.Endpoints;

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
