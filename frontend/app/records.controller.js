// =====================================================================
// RecordsController - the records table + Teacher's add/edit/delete form.
// Requirement §10 (CRUD) and §11 (role-based UI rendering):
//   Student -> read-only table
//   Teacher -> table + form + Edit/Delete buttons
// =====================================================================
(function () {
    'use strict';

    angular.module('schoolApp').controller('RecordsController', RecordsController);

    RecordsController.$inject = ['$filter', '$window', 'authService', 'recordService', 'apiError'];

    function RecordsController($filter, $window, authService, recordService, apiError) {
        var vm = this;

        vm.isTeacher = authService.isTeacher();
        vm.records = [];
        vm.students = [];
        vm.loading = false;
        vm.error = '';
        vm.message = '';
        vm.editingId = null;            // null = adding, number = editing that record
        vm.form = emptyForm();

        vm.load = load;
        vm.save = save;
        vm.edit = edit;
        vm.cancelEdit = cancelEdit;
        vm.remove = remove;

        activate();

        function activate() {
            load();
            if (vm.isTeacher) {
                recordService.getStudents()
                    .then(function (students) { vm.students = students; })
                    .catch(showError);
            }
        }

        function load() {
            vm.loading = true;
            return recordService.getAll()
                .then(function (records) { vm.records = records; })
                .catch(showError)
                .finally(function () { vm.loading = false; });
        }

        function save() {
            vm.error = '';
            vm.message = '';

            var payload = {
                studentId: vm.form.studentId,
                subject: vm.form.subject,
                marks: vm.form.marks,
                examDate: $filter('date')(vm.form.examDate, 'yyyy-MM-dd')   // avoid UTC date shift
            };

            var request = vm.editingId === null
                ? recordService.create(payload)
                : recordService.update(vm.editingId, payload);

            var wasEditing = vm.editingId !== null;

            return request
                .then(function () {
                    vm.message = wasEditing ? 'Record updated.' : 'Record added.';
                    cancelEdit();
                    return load();
                })
                .catch(showError);
        }

        function edit(record) {
            vm.editingId = record.recordId;
            vm.form = {
                studentId: record.studentId,
                subject: record.subject,
                marks: record.marks,
                examDate: new Date(record.examDate)
            };
            vm.message = '';
            vm.error = '';
        }

        function cancelEdit() {
            vm.editingId = null;
            vm.form = emptyForm();
        }

        function remove(record) {
            if (!$window.confirm('Delete ' + record.subject + ' for ' + record.studentName + '?')) {
                return;
            }
            vm.error = '';
            return recordService.remove(record.recordId)
                .then(function () {
                    vm.message = 'Record deleted.';
                    if (vm.editingId === record.recordId) {
                        cancelEdit();
                    }
                    return load();
                })
                .catch(showError);
        }

        function emptyForm() {
            return { studentId: null, subject: '', marks: null, examDate: null };
        }

        function showError(response) {
            vm.error = apiError.describe(response);
        }
    }
})();
