// =====================================================================
// authService - talks to /api/auth and remembers who is logged in.
// The login response { token, userId, fullName, role } is kept in
// localStorage so a page refresh does not log the user out.
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').factory('authService', authService);

    authService.$inject = ['$http', '$window', 'API_BASE_URL'];

    function authService($http, $window, API_BASE_URL) {
        var STORAGE_KEY = 'schoolApp.session';

        return {
            register: register,
            login: login,
            logout: logout,
            getSession: getSession,
            getToken: getToken,
            isLoggedIn: isLoggedIn,
            isTeacher: isTeacher
        };

        // POST /api/auth/register -> 201
        function register(form) {
            return $http.post(API_BASE_URL + '/auth/register', form)
                .then(function (response) { return response.data; });
        }

        // POST /api/auth/login -> 200 { token, userId, fullName, role }
        function login(email, password) {
            return $http.post(API_BASE_URL + '/auth/login', { email: email, password: password })
                .then(function (response) {
                    $window.localStorage.setItem(STORAGE_KEY, JSON.stringify(response.data));
                    return response.data;
                });
        }

        function logout() {
            $window.localStorage.removeItem(STORAGE_KEY);
        }

        function getSession() {
            var raw = $window.localStorage.getItem(STORAGE_KEY);
            return raw ? JSON.parse(raw) : null;
        }

        function getToken() {
            var session = getSession();
            return session ? session.token : null;
        }

        function isLoggedIn() {
            return getSession() !== null;
        }

        // Used ONLY to show/hide buttons. Real security is the API's
        // [Authorize(Roles = "Teacher")] - it returns 403 even if someone edits this.
        function isTeacher() {
            var session = getSession();
            return !!session && session.role === 'Teacher';
        }
    }
})();
