using Cinema.Contracts;
using Cinema.Identity.Data;
using Cinema.Identity.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Identity.Consumers;

internal sealed class UserMessageCountChangedConsumer(IdentityDb db) : IConsumer<UserMessageCountChanged>
{
    public Task Consume(ConsumeContext<UserMessageCountChanged> context) =>
        db.Profiles
            .Where(p => p.UserId == context.Message.UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.ChatMessageCount, context.Message.Count), context.CancellationToken);
}

internal sealed class SyncRequestedConsumer(UserDirectory directory) : IConsumer<SyncRequested>
{
    public async Task Consume(ConsumeContext<SyncRequested> context)
    {
        var users = await directory.GetAllChangedEventsAsync(context.CancellationToken);
        await context.PublishBatch(users, context.CancellationToken);
    }
}
