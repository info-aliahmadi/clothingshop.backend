using Hydra.Socials.Core.Instagram.Interfaces;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramCommentJobs
    {
        private readonly IInstagramCommentService _commentService;

        public InstagramCommentJobs(IInstagramCommentService commentService)
        {
            _commentService = commentService;
        }

        public Task SyncDue() => _commentService.SyncDueAsync();
    }
}
