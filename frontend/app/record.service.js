// =====================================================================
// recordService - all calls to /api/records and /api/users.
// Controllers never build URLs themselves; they call these methods.
// The JWT is added automatically by authInterceptor.
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').factory('recordService', recordService);

    recordService.$inject = ['$http', 'API_BASE_URL'];

    function recordService($http, API_BASE_URL) {
        var recordsUrl = API_BASE_URL + '/records';

        return {
            getAll: getAll,
            create: create,
            update: update,
            remove: remove,
            getStudents: getStudents
        };

        function getAll() {                                   // READ   -> 200
            return $http.get(recordsUrl).then(unwrap);
        }

        function create(record) {                              // CREATE -> 201 (Teacher)
            return $http.post(recordsUrl, record).then(unwrap);
        }

        function update(id, record) {                          // UPDATE -> 204 (Teacher)
            return $http.put(recordsUrl + '/' + id, record).then(unwrap);
        }

        function remove(id) {                                  // DELETE -> 204 (Teacher)
            return $http.delete(recordsUrl + '/' + id).then(unwrap);
        }

        function getStudents() {                               // dropdown data (Teacher)
            return $http.get(API_BASE_URL + '/users/students').then(unwrap);
        }

        function unwrap(response) {
            return response.data;
        }
    }
})();
