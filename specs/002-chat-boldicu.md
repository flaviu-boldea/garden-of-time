# GOT-002: Boldicu chat assistant

Status: draft

## Intent
Visitors meet a friendly, visible assistant named Boldicu on every page. It greets them,
suggests what it can help with, and answers with details when a suggestion is chosen.

## Acceptance criteria
1. **GOT-002.1** [draft] The assistant introduces itself as Boldicu in its greeting and in the chat header.
2. **GOT-002.2** [draft] The chat launcher shows Boldicu's face and is visually prominent on every page.
3. **GOT-002.3** [draft] The launcher is gently animated (for example a bob, pulse or blink) and the animation is disabled when the visitor prefers reduced motion.
4. **GOT-002.4** [draft] After a few seconds with the chat closed, a short teaser bubble invites the visitor to open it; it disappears once the chat is opened.
5. **GOT-002.5** [draft] The first screen of the chat offers suggestion buttons for the main topics: about the garden, prices, therapeutic alley, experiences, directions and booking.
6. **GOT-002.6** [draft] Choosing a suggestion sends it as the visitor's message and the assistant replies with details for that topic.
7. **GOT-002.7** [draft] The suggestion buttons are hidden once the visitor has sent a first message.
8. **GOT-002.8** [draft] The assistant refers to itself as Boldicu, answers in the visitor's language, and does not send visitors to the website it is embedded in.

## Notes
- Open questions: exact topic list and wording of the buttons; whether suggestions reappear later in the conversation.
- Greeting draft (RO): "Bună! Sunt Boldicu, asistentul Grădinii Timpului. Cu ce te pot ajuta?"
- Implementation is deferred; criteria stay `[draft]` until tests exist.
