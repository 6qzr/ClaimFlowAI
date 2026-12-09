# Tasks

All tasks belong to T5. Days follow the three-sprint plan and the board issues.

## 1. Days 2-5: Models, configuration, screens and contracts

- [x] 1.1 [docs] Design the rule, notification and metric data models (Day 2, #12)
- [x] 1.2 [api] Add the `admin` tables, seed data and first migration (Day 3, #18)
- [x] 1.3 [api] Map the configuration endpoints with validation and tests (Day 3, #18)
- [ ] 1.4 [web] Add the administration screen: departments, categories, settings (Day 4, #23)
- [ ] 1.5 [web] Add the management dashboard with sample numbers (Day 4, #23)
- [ ] 1.6 [api] Add an event stub that creates sample notifications and the inbox endpoint (Day 4, #23)
- [ ] 1.7 [docs] Write `contracts/openapi/admin.yaml`, the event schema and sample payloads (Day 5, #28)
- [ ] 1.8 [docs] Verify: T1 to T4 approve the contracts (Day 5 sign-off; API example and screenshots)

## 2. Days 6-10: Rules, events and metrics

- [ ] 2.1 [api] Users, departments and role checks once the token service is in (Day 6, #33)
- [ ] 2.2 [api] Category, checklist and routing rules read by T2, T3 and T4 (Day 7, #38)
- [ ] 2.3 [api] Store events once per recipient and keep the delivery log (Day 8, #43)
- [ ] 2.4 [api] Volume, outstanding, aging and workload with filters (Day 9, #48)
- [ ] 2.5 [web] Inbox in the chat frame, and screens connected to the API (Day 10, #55)
- [ ] 2.6 [docs] Verify: demo of a rule change, a simulated event and the dashboard (Day 10; screenshot and log)

## 3. Days 11-15: n8n and the AI summary

- [ ] 3.1 [n8n] Event workflow: receive, deduplicate, notify, record the attempt (Day 11)
- [ ] 3.2 [n8n] Daily digest and the reminder and escalation paths (Day 12)
- [ ] 3.3 [ai] Summary endpoint that receives only the computed metrics (Day 13)
- [ ] 3.4 [ai] Check the summary's numbers against its input (Day 14)
- [ ] 3.5 [docs] Verify: workflow run, summary and the AI-unavailable path (Day 15; log)

## 4. Days 16-20: Hardening

- [ ] 4.1 [n8n] Webhook schema, retries with backoff and idempotency checks (Day 16)
- [ ] 4.2 [api] Connect the real events from T3 and T4 in place of the stub (Day 17)
- [ ] 4.3 [docs] Verify: n8n down, AI down and duplicate event scenarios (Days 18-20; log and demo)
