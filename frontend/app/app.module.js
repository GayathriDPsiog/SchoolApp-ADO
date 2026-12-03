// =====================================================================
// app.module.js - creates the AngularJS application ("module").
// Loaded FIRST: every other file registers itself on this module.
// =====================================================================
(function () {
    'use strict';

    angular
        .module('schoolApp', [])

        // One place for the API address (the port from Step 4).
        .constant('API_BASE_URL', 'https://localhost:44310/api')

        // Register the HTTP interceptor: it adds the JWT to EVERY request automatically.
        .config(['$httpProvider', function ($httpProvider) {
            $httpProvider.interceptors.push('authInterceptor');
        }]);
})();
