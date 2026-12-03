// Karma = the test RUNNER. It starts Chrome (headless = no window),
// loads AngularJS + our app + the Jasmine specs, runs them, prints results.
module.exports = function (config) {
    config.set({
        frameworks: ['jasmine'],

        // Load order matters: AngularJS -> angular-mocks -> app module -> rest of app -> tests
        files: [
            'node_modules/angular/angular.js',
            'node_modules/angular-mocks/angular-mocks.js',
            'app/app.module.js',
            'app/**/*.js',
            'tests/**/*.spec.js'
        ],

        browsers: ['ChromeHeadless'],
        reporters: ['progress'],
        singleRun: true
    });
};
