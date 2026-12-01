# GOT-001: Booking requests

Status: active

## Intent
Visitors request the garden for an event on a specific date. The system must accept
valid requests, keep a date from being double-booked, and reject bad input with a clear error.

## Acceptance criteria
1. **GOT-001.1** A valid booking is created and its date becomes unavailable.
2. **GOT-001.2** Booking a date that is already taken is rejected.
3. **GOT-001.3** A request with an invalid email, or fewer than 1 or more than 150 guests, is rejected.
4. **GOT-001.4** A booking for a past date is rejected; a booking for today is accepted.
5. **GOT-001.5** [draft] The requester receives a confirmation email after a successful booking.
