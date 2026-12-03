// =====================================================================
// Jasmine tests for authService and authInterceptor.
// $httpBackend (from angular-mocks) FAKES the API: no real HTTP calls,
// no running backend needed - the frontend equivalent of Moq.
// =====================================================================
describe('authService', function () {
    var API = 'https://localhost:44310/api';
    var authService, $httpBackend, $window;

    beforeEach(module('schoolApp'));

    beforeEach(inject(function (_authService_, _$httpBackend_, _$window_) {
        authService = _authService_;
        $httpBackend = _$httpBackend_;
        $window = _$window_;
        $window.localStorage.clear();
    }));

    afterEach(function () {
        $httpBackend.verifyNoOutstandingExpectation();   // every expected call happened
        $httpBackend.verifyNoOutstandingRequest();       // no unexpected calls left
        $window.localStorage.clear();
    });

    it('stores the session after a successful login (API success)', function () {
        // Arrange
        $httpBackend.expectPOST(API + '/auth/login', { email: 't@test.com', password: 'Teacher@123' })
            .respond(200, { token: 'abc', userId: 5, fullName: 'Test Teacher', role: 'Teacher' });
        var result;

        // Act
        authService.login('t@test.com', 'Teacher@123').then(function (r) { result = r; });
        $httpBackend.flush();

        // Assert
        expect(result.token).toBe('abc');
        expect(authService.isLoggedIn()).toBeTrue();
        expect(authService.getToken()).toBe('abc');
        expect(authService.isTeacher()).toBeTrue();
    });

    it('stores nothing when login fails with 401 (API error)', function () {
        $httpBackend.expectPOST(API + '/auth/login')
            .respond(401, { message: 'Invalid email or password.' });
        var error;

        authService.login('t@test.com', 'wrong').catch(function (e) { error = e; });
        $httpBackend.flush();

        expect(error.status).toBe(401);
        expect(authService.isLoggedIn()).toBeFalse();
    });

    it('treats a Student as not a teacher (role check)', function () {
        $window.localStorage.setItem('schoolApp.session',
            JSON.stringify({ token: 'x', userId: 6, fullName: 'Test Student', role: 'Student' }));

        expect(authService.isLoggedIn()).toBeTrue();
        expect(authService.isTeacher()).toBeFalse();
    });

    it('logout clears the session', function () {
        $window.localStorage.setItem('schoolApp.session', JSON.stringify({ token: 'x', role: 'Teacher' }));

        authService.logout();

        expect(authService.isLoggedIn()).toBeFalse();
        expect(authService.getToken()).toBeNull();
    });
});

describe('authInterceptor', function () {
    var API = 'https://localhost:44310/api';
    var $http, $httpBackend, $window, $rootScope, authService;

    beforeEach(module('schoolApp'));

    beforeEach(inject(function (_$http_, _$httpBackend_, _$window_, _$rootScope_, _authService_) {
        $http = _$http_;
        $httpBackend = _$httpBackend_;
        $window = _$window_;
        $rootScope = _$rootScope_;
        authService = _authService_;
        $window.localStorage.clear();
    }));

    afterEach(function () {
        $httpBackend.verifyNoOutstandingExpectation();
        $httpBackend.verifyNoOutstandingRequest();
        $window.localStorage.clear();
    });

    it('adds "Authorization: Bearer <token>" to requests when logged in', function () {
        $window.localStorage.setItem('schoolApp.session', JSON.stringify({ token: 'abc', role: 'Student' }));

        $httpBackend.expectGET(API + '/records', function (headers) {
            return headers.Authorization === 'Bearer abc';
        }).respond(200, []);

        $http.get(API + '/records');
        $httpBackend.flush();
    });

    it('sends no Authorization header when logged out', function () {
        $httpBackend.expectGET(API + '/records', function (headers) {
            return headers.Authorization === undefined;
        }).respond(401);

        $http.get(API + '/records').catch(angular.noop);
        $httpBackend.flush();
    });

    it('logs out and broadcasts auth:expired when the API returns 401', function () {
        $window.localStorage.setItem('schoolApp.session', JSON.stringify({ token: 'old', role: 'Teacher' }));
        spyOn($rootScope, '$broadcast').and.callThrough();
        $httpBackend.expectGET(API + '/records').respond(401);

        $http.get(API + '/records').catch(angular.noop);
        $httpBackend.flush();

        expect(authService.isLoggedIn()).toBeFalse();
        expect($rootScope.$broadcast).toHaveBeenCalledWith('auth:expired');
    });
});
