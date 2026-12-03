// =====================================================================
// AuthController - the Login and Register forms (requirement §9).
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').controller('AuthController', AuthController);

    AuthController.$inject = ['$scope', '$filter', 'authService', 'apiError'];

    function AuthController($scope, $filter, authService, apiError) {
        var auth = this;

        auth.mode = 'login';             // 'login' or 'register' tab
        auth.busy = false;
        auth.error = '';
        auth.success = '';
        auth.credentials = { email: '', password: '' };
        auth.newUser = { fullName: '', dateOfBirth: null, designation: 'Student', email: '', password: '' };

        auth.switchMode = switchMode;
        auth.login = login;
        auth.register = register;

        function switchMode(mode) {
            auth.mode = mode;
            auth.error = '';
            auth.success = '';
        }

        function login() {
            auth.busy = true;
            auth.error = '';
            return authService.login(auth.credentials.email, auth.credentials.password)
                .then(function () {
                    $scope.$emit('auth:loggedIn');          // tell ShellController
                })
                .catch(function (response) {
                    auth.error = apiError.describe(response);
                })
                .finally(function () {
                    auth.busy = false;
                });
        }

        function register() {
            auth.busy = true;
            auth.error = '';

            var payload = angular.extend({}, auth.newUser, {
                // Send "yyyy-MM-dd". Sending a JS Date would be converted to UTC
                // and in India (UTC+5:30) the date would shift to the previous day.
                dateOfBirth: $filter('date')(auth.newUser.dateOfBirth, 'yyyy-MM-dd')
            });

            return authService.register(payload)
                .then(function () {
                    auth.credentials.email = auth.newUser.email;   // pre-fill login form
                    auth.credentials.password = '';
                    switchMode('login');
                    auth.success = 'Account created. Please log in.';
                })
                .catch(function (response) {
                    auth.error = apiError.describe(response);      // e.g. 409 "Email is already registered."
                })
                .finally(function () {
                    auth.busy = false;
                });
        }
    }
})();
