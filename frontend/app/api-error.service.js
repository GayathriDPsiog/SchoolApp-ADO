// =====================================================================
// apiError - turns any failed API response into one readable sentence.
// Handles: our { message } bodies, ASP.NET validation ProblemDetails
// ({ errors: { Field: [msgs] } }), and "API not reachable" (status -1).
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').factory('apiError', apiError);

    apiError.$inject = ['API_BASE_URL'];

    function apiError(API_BASE_URL) {
        return {
            describe: function (response) {
                if (!response || response.status === -1 || response.status === 0) {
                    return 'Cannot reach the API. Is it running at ' + API_BASE_URL + '?';
                }

                var data = response.data || {};

                if (data.message) {
                    return data.message;                        // e.g. "Invalid email or password."
                }
                if (data.errors) {                              // [ApiController] 400 validation errors
                    var messages = [];
                    angular.forEach(data.errors, function (list) {
                        messages = messages.concat(list);
                    });
                    if (messages.length) {
                        return messages.join(' ');
                    }
                }
                if (response.status === 403) {
                    return 'You are not allowed to do this (Teachers only).';
                }
                if (response.status === 404) {
                    return 'The record no longer exists.';
                }
                return data.title || ('Request failed (HTTP ' + response.status + ').');
            }
        };
    }
})();
