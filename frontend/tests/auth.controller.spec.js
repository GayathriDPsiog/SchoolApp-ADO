// =====================================================================
// Jasmine tests for AuthController (login + register forms).
// =====================================================================
describe('AuthController', function () {
    var API = 'https://localhost:44310/api';
    var $controller, $httpBackend, $window, $rootScope;

    beforeEach(module('schoolApp'));

    beforeEach(inject(function (_$controller_, _$httpBackend_, _$window_, _$rootScope_) {
        $controller = _$controller_;
        $httpBackend = _$httpBackend_;
        $window = _$window_;
        $rootScope = _$rootScope_;
        $window.localStorage.clear();
    }));

    afterEach(function () {
        $httpBackend.verifyNoOutstandingExpectation();
        $httpBackend.verifyNoOutstandingRequest();
        $window.localStorage.clear();
    });

    function createController() {
        var scope = $rootScope.$new();
        spyOn(scope, '$emit').and.callThrough();
        var auth = $controller('AuthController', { $scope: scope });
        return { auth: auth, scope: scope };
    }

    it('login success tells the shell the user is logged in', function () {
        var c = createController();
        c.auth.credentials = { email: 'teacher@test.com', password: 'Teacher@123' };
        $httpBackend.expectPOST(API + '/auth/login')
            .respond(200, { token: 'abc', userId: 5, fullName: 'Test Teacher', role: 'Teacher' });

        c.auth.login();
        $httpBackend.flush();

        expect(c.scope.$emit).toHaveBeenCalledWith('auth:loggedIn');
        expect(c.auth.error).toBe('');
        expect(c.auth.busy).toBeFalse();
    });

    it('login failure shows the API message', function () {
        var c = createController();
        c.auth.credentials = { email: 'teacher@test.com', password: 'wrong' };
        $httpBackend.expectPOST(API + '/auth/login')
            .respond(401, { message: 'Invalid email or password.' });

        c.auth.login();
        $httpBackend.flush();

        expect(c.auth.error).toBe('Invalid email or password.');
        expect(c.scope.$emit).not.toHaveBeenCalledWith('auth:loggedIn');
    });

    it('register sends the date of birth as yyyy-MM-dd and switches to login', function () {
        var c = createController();
        c.auth.newUser = {
            fullName: 'Asha', dateOfBirth: new Date(2004, 4, 10),
            designation: 'Student', email: 'asha@test.com', password: 'Student@123'
        };
        $httpBackend.expectPOST(API + '/auth/register', {
            fullName: 'Asha', dateOfBirth: '2004-05-10',
            designation: 'Student', email: 'asha@test.com', password: 'Student@123'
        }).respond(201, {});

        c.auth.register();
        $httpBackend.flush();

        expect(c.auth.mode).toBe('login');
        expect(c.auth.success).toBe('Account created. Please log in.');
        expect(c.auth.credentials.email).toBe('asha@test.com');
    });

    it('register with an existing email shows the 409 message', function () {
        var c = createController();
        c.auth.switchMode('register');          // user clicks the Register tab first
        c.auth.newUser = {
            fullName: 'Asha', dateOfBirth: new Date(2004, 4, 10),
            designation: 'Student', email: 'student@test.com', password: 'Student@123'
        };
        $httpBackend.expectPOST(API + '/auth/register')
            .respond(409, { message: 'Email is already registered.' });

        c.auth.register();
        $httpBackend.flush();

        expect(c.auth.error).toBe('Email is already registered.');
        expect(c.auth.mode).toBe('register');
    });
});
