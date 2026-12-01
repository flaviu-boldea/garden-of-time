# GOT-002: Chatbot

Status: active

## Intent
Visitors chat with an assistant that answers questions about the garden and the area and
helps them book an event. The model calls plugin functions (`GardenInfoPlugin`, `BookingPlugin`)
for facts and bookings, so those functions must be deterministic and safe; the `/api/chat`
endpoint must validate input and degrade gracefully. Model wording itself is not tested here.

## Acceptance criteria
1. **GOT-002.1** Garden info returns the configured `Garden:Info` text.
2. **GOT-002.2** Garden info falls back to a default description when nothing is configured.
3. **GOT-002.3** Area info returns the configured `Garden:AreaInfo` text, or a "not configured" message when absent.
4. **GOT-002.4** Checking availability reports "Available" for a free date and "Not available" for a booked one.
5. **GOT-002.5** Checking availability or creating a booking with an unparseable date returns "Invalid date." instead of throwing.
6. **GOT-002.6** Creating a booking with valid details returns a confirmation with a reference, and the date becomes unavailable.
7. **GOT-002.7** A booking that the booking rules reject (taken date, bad email, bad guest count, past date) returns "Booking failed: <reason>" instead of throwing.
8. **GOT-002.8** [draft] `/api/chat` returns 503 with an error when the chatbot is not configured.
9. **GOT-002.9** [draft] `/api/chat` rejects an empty message or one longer than 2000 characters with 400.
10. **GOT-002.10** [draft] Only the last 20 history messages are sent to the model, and only `user`/`assistant` roles are accepted.
11. **GOT-002.11** [draft] The assistant replies in the visitor's language and does not invent facts (needs an LLM evaluation, not a unit test).
