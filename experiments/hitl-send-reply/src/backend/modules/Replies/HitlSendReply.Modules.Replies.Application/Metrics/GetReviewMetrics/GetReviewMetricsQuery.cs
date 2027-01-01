using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Metrics;

namespace HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;

public sealed record GetReviewMetricsQuery : IQuery<ReviewMetricsDto>;
