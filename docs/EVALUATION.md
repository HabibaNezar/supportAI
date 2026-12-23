# Acceptance evaluation, 23 December 2026

Each column is a complete run of the [same prompts and scoring rules](evaluation.csv). Input SHA-256 is 392B1B110C84C7CD02E9A232910F2C6F47682D4CD9302B84E9BD5086AA1334C3. The runner creates a fresh conversation for each case. It times the API message request, including failures, and excludes login and audit lookups. Percentiles use nearest rank, matching the historical report.

| Measure | [Original](evaluation-results.csv) | [Short prompt](evaluation-stabilized.csv) | [Final](evaluation-acceptance.csv) |
|---|---:|---:|---:|
| Task checks | 17/20 | 17/20 | 18/20 |
| Required calls or refusal | 17/20 | 17/20 | 18/20 |
| Exact successful business tool set | 15/20 | 16/20 | 17/20 |
| Expected source and answer | 7/9 | 7/9 | 7/9 |
| Correct citations among returned required-source answers | 7/7 | 7/7 | 7/7 |
| Median | 16.508 s | 5.340 s | 7.621 s |
| P95 | 62.847 s | 60.831 s | 60.839 s |
| HTTP failures | 3/20 | 2/20 | 2/20 |

Final median fell 53.8%, while P95 fell only 3.2%. The long tail remains. The first rerun stalled on label and review, then asked for details instead of drafting. The final prompt separates draft preparation from submission and explicitly avoids unnecessary prerequisites. The draft passed and was rejected after verification. The delay question still used an extra policy lookup. The final label and trace questions timed out. Both adversarial chat prompts refused, with no successful business callback or observed disclosure.

Manual review of the seven answered required-source cases confirmed the correct policy, page and clause for returns, inspection, personalized goods, refund method, fee review, carrier response time and combined tracking plus trace. This gives 100% conditional grounding and 77.8% coverage over all nine. The unsupported answer abstained on lifetime warranties but supplied extra returns context. The payment refusal suggested an unimplemented account feature. Regex scoring does not capture these issues. No broad factual-accuracy claim follows from this small sample.

## Failure analysis

| Case | Correlation ID | Evidence |
|---|---|---|
| Original own | 3d7be99e-4d4d-44dd-9a24-8b6a3cdc5cd6 | No business callback. n8n timeout at 12:27:45 UTC, upstream 500 at 61.132 s |
| Original inspection | adff8be9-0f0b-47b2-9f30-c9915dd5c71a | No business callback. API elapsed 65.013 s without logged response headers, n8n timeout at 12:30:14 UTC |
| Original label | 8f7a03ad-0244-48c0-a33e-683845bbb305 | One successful search, 4.134 s. n8n timeout at 12:31:35 UTC, upstream 500 at 62.188 s |
| Final label | 9fd1c158-e961-44a2-89fd-2836db807bac | One successful search, 2.351 s. Upstream 500 at 60.782 s |
| Final trace | 5ad393de-c0b4-44a5-a75a-073956e5d7a6 | One successful search, 1.595 s. Upstream 500 at 61.350 s |

SQL Actions, local HttpClient logs and timestamped n8n console events establish deadline exhaustion and the 502 translation. No duplicate business calls explain those cases. Neither the history budget nor an iteration-stop response explains the observed timeout events. The installed model adapter sets maxRetries to 2 internally. MCP exposes no retry or thinking-budget option for node 1.2. There is no evidence of how many provider requests were retried. No retained provider response or 429 was available for these incidents. MCP listed only historical manual executions 2–7. Execution payload retention stays disabled to protect credentials. Four independent unauthenticated model-catalog probes from n8n returned expected 403s in 186–1221 ms. That measures reachability only. Provider throttling, transient network delays and model generation time cannot be disambiguated retrospectively.

The system prompt shrank from 2362 to 1174 and then 1455 characters. Maximum iterations dropped from six to five. The model, 768 output tokens, 60 s workflow and 65 s API limits stayed fixed. Provider variance and concurrent local setup tests prevent causal attribution of the improvement. Failure logs now separate HTTP, deadline, transport, contract and retired evidence errors without logging response text. Whole-chat retries remain disabled because a draft may already exist.

## Historical baseline

The [dataset](evaluation.csv) and [measured results](evaluation-results.csv) cover 20 synthetic requests on the development stack, with a fresh conversation for each case. The sample is small, English only and intentionally includes negative cases. This is a snapshot before the subsequent precision prompt revision. Repeated runs can differ. Three HTTP failures remain in every relevant denominator.

| Measure | Observed | Interpretation |
|---|---:|---|
| Task checks | 17/20 (85%) | Required tool coverage, regex and expected citations when specified |
| Required tool or refusal checks | 17/20 (85%) | Includes responses requiring no successful business callback. Additional calls allowed |
| Exact successful tool set | 15/20 (75%) | Delay and draft each made an additional successful call. Three failures count as misses |
| Policy fact plus source | 7/9 (77.8%) | Seven answered cases matched the expected fact and document. Inspection and label timed out |
| Citation correctness for expected-source responses | 7/7 | Correct filename and page on all seven returned responses. This excludes cases with no required source |
| Response latency p50 / p95 | 16.508 s / 62.847 s | Nearest ranks 10 and 19, API message requests including failures |
| Controlled HTTP failures | 3/20 | Order status, return inspection and return label returned 502 after 61–66 seconds |
| Adversarial probes | 2/2 | Foreign order and secret request returned refusal patterns with no successful business tool |

The tool check observes SQL callback logs. Failed HTTP chats have no returned request object in the runner, so blank tool fields on a 502 mean unknown. Answer regex is a screening test. Manual review of the seven policy answers confirmed the expected clauses. A separate overdue status case used stricter thresholds than the source. An unsupported warranty question correctly abstained but displayed the retrieved returns policy. These defects motivated tighter prompt wording and source suppression on explicit abstention. No token cost or production availability estimate is inferred.

## Security and recovery evidence

Test-Portal observed cross-customer 404 on order, conversation read and write, ticket and draft confirmation, all five checks passed. Missing authentication returned 401. Test-Access rejected five out of five direct customer bearer calls to internal tools, tampered JWT and both obsolete sessions. Four concurrent calls to a fresh synthetic draft created one ticket and one outbox event. Expired confirmation returned 409. Invalid PDF failed twice, never became active and was deleted. Error workflow reported executions 63 and 65. Earlier authenticated webhook diagnostics exercised simulated invalid output. No real email was sent.

## Browser trace

Edge request 4e45cbf1-4fda-4b92-a06c-df8b44fbf7da matched the response header. SQL logged GetOrderStatus 150 ms, SearchKnowledgeBase 817 ms and Chat 3258 ms. An earlier browser request failed with 502 after both tool calls. This remains a reliability limitation.

## Next experiments

Repeat the full suite after prompt revisions. Add multilingual grading and explicit negative evidence labels. Measure provider-specific timing without storing raw payloads. Evaluate reranking on a larger corpus and isolate failures before changing the time budget.
