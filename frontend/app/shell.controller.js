// =====================================================================
// ShellController - the outer page: navbar, who is logged in, logout.
// Decides which screen is shown: login/register OR records.
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').controller('ShellController', ShellController);

    ShellController.$inject = ['$scope', 'authService'];

    function ShellController($scope, authService) {
        var shell = this;

        shell.session = authService.getSession();   // null = logged out
        shell.notice = '';
        shell.logout = logout;

        // Sent up by AuthController after a successful login
        $scope.$on('auth:loggedIn', function () {
            shell.notice = '';
            shell.session = authService.getSession();
        });

        // Broadcast by authInterceptor when the API answers 401 (token expired)
        $scope.$on('auth:expired', function () {
            shell.session = null;
            shell.notice = 'Your session has expired. Please log in again.';
        });

        function logout() {
            authService.logout();
            shell.session = null;
            shell.notice = '';
        }
    }
})();
