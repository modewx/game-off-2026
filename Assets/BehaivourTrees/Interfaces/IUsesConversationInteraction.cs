// Nodes that implement this get the Conversation Interaction they sit under.
public interface IUsesConversationInteraction
{
    void SetConversationInteraction(ConversationInteractionModifier interaction);

    ConversationInteractionModifier GetConversationInteraction();
}
