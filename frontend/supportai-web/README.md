# SupportAI local status

Use Node 24.24.0 and npm 11.6.2. Run npm ci, npm run build and npm test -- --watch=false here. The test runner uses a single thread to reduce startup overhead. Start the API using the [root instructions](../../README.md), then run npm start and open http://localhost:4200. Only the development API at http://localhost:5080 receives browser health requests.
