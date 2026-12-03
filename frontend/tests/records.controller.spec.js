// =====================================================================
// Jasmine tests for RecordsController:
//   - successful API responses        - error responses
//   - role-based UI (Student vs Teacher)
// =====================================================================
describe('RecordsController', function () {
    var API = 'https://localhost:44310/api';
    var $controller, $httpBackend, $window, $rootScope, $compile;

    var sampleRecords = [
        { recordId: 1, studentId: 6, studentName: 'Test Student', subject: 'Maths', marks: 80, examDate: '2026-11-15T00:00:00', createdBy: 5 }
    ];
    var sampleStudents = [{ userId: 6, fullName: 'Test Student', email: 'student@test.com' }];

    beforeEach(module('schoolApp'));

    beforeEach(inject(function (_$controller_, _$httpBackend_, _$window_, _$rootScope_, _$compile_) {
        $controller = _$controller_;
        $httpBackend = _$httpBackend_;
        $window = _$window_;
        $rootScope = _$rootScope_;
        $compile = _$compile_;
        $window.localStorage.clear();
    }));

    afterEach(function () {
        $httpBackend.verifyNoOutstandingExpectation();
        $httpBackend.verifyNoOutstandingRequest();
        $window.localStorage.clear();
    });

    function loginAs(role) {
        $window.localStorage.setItem('schoolApp.session',
            JSON.stringify({ token: 'test-token', userId: 1, fullName: 'Someone', role: role }));
    }

    // ---------- successful API responses ----------

    it('Teacher: loads the records and the student list', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);

        var vm = $controller('RecordsController');
        $httpBackend.flush();

        expect(vm.isTeacher).toBeTrue();
        expect(vm.records.length).toBe(1);
        expect(vm.students.length).toBe(1);
        expect(vm.error).toBe('');
    });

    it('Student: loads the records but never requests the student list', function () {
        loginAs('Student');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        // No expectation for /users/students: if the controller called it,
        // $httpBackend would fail the test with "Unexpected request".

        var vm = $controller('RecordsController');
        $httpBackend.flush();

        expect(vm.isTeacher).toBeFalse();
        expect(vm.records.length).toBe(1);
    });

    it('Teacher: creating a record sends the date as yyyy-MM-dd and reloads the list', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, []);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);
        var vm = $controller('RecordsController');
        $httpBackend.flush();

        vm.form = { studentId: 6, subject: 'Maths', marks: 87.5, examDate: new Date(2026, 10, 15) };
        $httpBackend.expectPOST(API + '/records',
            { studentId: 6, subject: 'Maths', marks: 87.5, examDate: '2026-11-15' })
            .respond(201, {});
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);

        vm.save();
        $httpBackend.flush();

        expect(vm.message).toBe('Record added.');
        expect(vm.records.length).toBe(1);
        expect(vm.editingId).toBeNull();
    });

    it('Teacher: delete asks for confirmation, then calls DELETE', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);
        var vm = $controller('RecordsController');
        $httpBackend.flush();

        spyOn($window, 'confirm').and.returnValue(true);
        $httpBackend.expectDELETE(API + '/records/1').respond(204);
        $httpBackend.expectGET(API + '/records').respond(200, []);

        vm.remove(sampleRecords[0]);
        $httpBackend.flush();

        expect($window.confirm).toHaveBeenCalled();
        expect(vm.message).toBe('Record deleted.');
        expect(vm.records.length).toBe(0);
    });

    it('Teacher: cancelling the confirmation sends no request', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);
        var vm = $controller('RecordsController');
        $httpBackend.flush();

        spyOn($window, 'confirm').and.returnValue(false);
        vm.remove(sampleRecords[0]);
        // afterEach's verifyNoOutstandingRequest proves no DELETE was sent
        expect($window.confirm).toHaveBeenCalled();
    });

    // ---------- error responses ----------

    it('shows the API message when loading records fails', function () {
        loginAs('Student');
        $httpBackend.expectGET(API + '/records').respond(500, { message: 'Database unavailable' });

        var vm = $controller('RecordsController');
        $httpBackend.flush();

        expect(vm.error).toBe('Database unavailable');
        expect(vm.records.length).toBe(0);
        expect(vm.loading).toBeFalse();
    });

    it('shows validation errors returned by the API (400)', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, []);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);
        var vm = $controller('RecordsController');
        $httpBackend.flush();

        vm.form = { studentId: 6, subject: 'Physics', marks: 150, examDate: new Date(2026, 10, 15) };
        $httpBackend.expectPOST(API + '/records')
            .respond(400, { errors: { Marks: ['Marks must be between 0 and 100.'] } });

        vm.save();
        $httpBackend.flush();

        expect(vm.error).toBe('Marks must be between 0 and 100.');
    });

    it('shows a friendly message when the API forbids the action (403)', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);
        var vm = $controller('RecordsController');
        $httpBackend.flush();

        spyOn($window, 'confirm').and.returnValue(true);
        $httpBackend.expectDELETE(API + '/records/1').respond(403);

        vm.remove(sampleRecords[0]);
        $httpBackend.flush();

        expect(vm.error).toBe('You are not allowed to do this (Teachers only).');
    });

    // ---------- role-based UI element visibility (rendered HTML) ----------
    // Compiles the same ng-if bindings used in index.html and checks what is visible.

    function render() {
        var element = $compile(
            '<div ng-controller="RecordsController as vm">' +
            '  <div id="recordFormCard" ng-if="vm.isTeacher">Add record form</div>' +
            '  <button class="delete-button" ng-if="vm.isTeacher">Delete</button>' +
            '  <span id="readOnlyBadge" ng-if="!vm.isTeacher">Read-only view</span>' +
            '</div>')($rootScope.$new());
        $httpBackend.flush();          // also runs a digest, so ng-if renders
        return element[0];
    }

    it('UI: Teacher sees the add/edit form and Delete buttons', function () {
        loginAs('Teacher');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);
        $httpBackend.expectGET(API + '/users/students').respond(200, sampleStudents);

        var el = render();

        expect(el.querySelector('#recordFormCard')).not.toBeNull();
        expect(el.querySelector('.delete-button')).not.toBeNull();
        expect(el.querySelector('#readOnlyBadge')).toBeNull();
    });

    it('UI: Student sees a read-only view with no form and no Delete buttons', function () {
        loginAs('Student');
        $httpBackend.expectGET(API + '/records').respond(200, sampleRecords);

        var el = render();

        expect(el.querySelector('#recordFormCard')).toBeNull();
        expect(el.querySelector('.delete-button')).toBeNull();
        expect(el.querySelector('#readOnlyBadge')).not.toBeNull();
    });
});
