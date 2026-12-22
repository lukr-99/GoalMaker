# ADR 0021: A task has a length; wake and bed stay on the device

The Day Dial needs to know how long a task takes and when the day is awake. The length belongs to the
task, so it is a synced, nullable column (`tasks.duration_minutes`): the composer, the connector and
both apps read the same number, and nothing is invented for old tasks (30 minutes is only drawn and
counted). Wake and bed times, the snap step and whether neighbours make room are settings on each
device, like quiet hours, so no new synced table or profile field is needed. The cost is that the two
devices can hold different times, and that an app with the new column can't push tasks to a server
that has not had migration 0032.
