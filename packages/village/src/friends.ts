/** Client to server, for signed-in players. Answered with an Ack. The changes arrive as PlayerSnapshots. */
export const FriendEvents = {
  /** Asks a player to be friends, or accepts if they asked first. */
  Ask: 'friends:ask',
  Answer: 'friends:answer',
  /** Ends a friendship, or takes back a request. */
  Remove: 'friends:remove',
  /** Ends a friendship if there is one, and refuses all requests from that player. */
  Block: 'friends:block',
  Unblock: 'friends:unblock',
  /** Invites a friend to the open village. */
  Invite: 'friends:invite',
  /** Joins the village of an invite, or turns it down. */
  AnswerInvite: 'friends:answerInvite',
} as const;
