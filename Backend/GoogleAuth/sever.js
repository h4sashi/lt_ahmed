// Retain the deployed entry-point filename and existing npm start command.
require('dotenv').config();
const { createAuthApp, getConfigurationIssues } = require('./auth-app');
const app = createAuthApp();
if (require.main === module) app.listen(process.env.PORT || 10000, () => {
    const issues = getConfigurationIssues();
    if (issues.length) {
        console.error('Cold State Google authentication unavailable. Fix these Render environment variables, then redeploy:');
        for (const issue of issues) console.error('- ' + issue);
    } else {
        console.log('Cold State Google authentication configured; credential verification happens during sign-in.');
    }
});
module.exports = app;
