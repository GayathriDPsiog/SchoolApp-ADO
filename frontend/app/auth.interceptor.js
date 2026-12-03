// =====================================================================
// authInterceptor - runs for EVERY $http call (requirement §11:
// "JWT tokens stored and sent via HTTP interceptors").
//   request:       adds  Authorization: Bearer <token>
//   responseError: on 401 (token missing/expired) -> log out
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').factory('authInterceptor', authInterceptor);

    // $injector is used instead of injecting authService directly to avoid a
    // circular dependency: $http -> interceptor -> authService -> $http.
    authInterceptor.$inject = ['$q', '$injector'];

    function authInterceptor($q, $injector) {
        return {
            request: function (config) {
                var token = $injector.get('authService').getToken();
                if (token) {
                    config.headers = config.headers || {};
                    config.headers.Authorization = 'Bearer ' + token;
                }
                return config;
            },

            responseError: function (rejection) {
                // 401 on a protected call = token expired or invalid.
                // (Not for the login call itself - a wrong password is also 401.)
                var isLoginCall = rejection.config && rejection.config.url &&
                                  rejection.config.url.indexOf('/auth/login') !== -1;

                if (rejection.status === 401 && !isLoginCall) {
                    $injector.get('authService').logout();
                    $injector.get('$rootScope').$broadcast('auth:expired');
                }
                return $q.reject(rejection);
            }
        };
    }
})();
