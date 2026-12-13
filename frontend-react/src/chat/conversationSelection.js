export function getBuyerThreadIds(messages, memberId) {
    const buyerIds = new Set();

    for (const message of messages) {
        const buyerId = message.senderId === memberId
            ? message.recipientId
            : message.senderId;

        if (buyerId && buyerId !== memberId) buyerIds.add(buyerId);
    }

    return [...buyerIds];
}

export function selectBuyerThread(messages, memberId, requestedBuyerId) {
    const buyerIds = getBuyerThreadIds(messages, memberId);
    return buyerIds.includes(requestedBuyerId) ? requestedBuyerId : buyerIds[0] || "";
}

export function getVisibleConversationMessages(messages, isSeller, selectedBuyerId) {
    if (!isSeller) return messages;
    if (!selectedBuyerId) return [];

    return messages.filter((message) =>
        message.senderId === selectedBuyerId || message.recipientId === selectedBuyerId
    );
}
