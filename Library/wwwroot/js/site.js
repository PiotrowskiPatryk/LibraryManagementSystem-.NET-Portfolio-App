// Site-wide JavaScript

// Auto-hide alerts after 5 seconds
document.addEventListener('DOMContentLoaded', function() {
    const alerts = document.querySelectorAll('.alert:not(.alert-permanent)');
    alerts.forEach(alert => {
        setTimeout(() => {
            const bsAlert = new bootstrap.Alert(alert);
            bsAlert.close();
        }, 5000);
    });
});

// API helper functions
const API_BASE_URL = '/api';

async function fetchAPI(endpoint, options = {}) {
    const token = localStorage.getItem('authToken');

    const defaultOptions = {
        headers: {
            'Content-Type': 'application/json',
            ...(token && { 'Authorization': `Bearer ${token}` })
        }
    };

    const response = await fetch(`${API_BASE_URL}${endpoint}`, {
        ...defaultOptions,
        ...options,
        headers: {
            ...defaultOptions.headers,
            ...options.headers
        }
    });

    if (!response.ok) {
        const error = await response.json().catch(() => ({ message: 'An error occurred' }));
        throw new Error(error.message || 'Request failed');
    }

    return response.json();
}

// Export for use in other scripts
window.API = {
    fetch: fetchAPI,
    BASE_URL: API_BASE_URL
};

// Authentication utility functions
const UserType = {
    USER: 0,
    LIBRARIAN: 1,
    ADMIN: 2
};

// BorrowStatus enum matches backend: Library.Models.Enums.BorrowStatus
const BorrowStatus = {
    WaitingForApproval: 0,
    Active: 1,
    Returned: 2,
    Confirmed: 3,
    Overdue: 4,
    Lost: 5,
    Denied: 6
};

// BorrowRequestStatus enum matches backend: Library.Models.Enums.BorrowRequestStatus
const BorrowRequestStatus = {
    Pending: 0,
    Approved: 1,
    Denied: 2,
    Cancelled: 3
};

// Status name and badge mappings - single source of truth
const StatusMappings = {
    BorrowStatus: {
        names: [
            'Waiting for Approval',              // 0
            'Active',                            // 1
            'Returned - Waiting for Confirmation', // 2
            'Returned - Approved by Librarian',  // 3
            'Overdue',                           // 4
            'Lost',                              // 5
            'Denied'                             // 6
        ],
        badgeClasses: [
            'bg-warning text-dark',  // 0: Waiting for Approval
            'bg-info',               // 1: Active
            'bg-info',               // 2: Returned - Waiting for Confirmation
            'bg-success',            // 3: Returned - Approved by Librarian
            'bg-danger',             // 4: Overdue
            'bg-dark',               // 5: Lost
            'bg-danger'              // 6: Denied
        ]
    },
    BorrowRequestStatus: {
        names: [
            'Pending',               // 0
            'Approved',              // 1
            'Denied',                // 2
            'Cancelled'              // 3
        ],
        badgeClasses: [
            'bg-warning text-dark',  // 0: Pending
            'bg-success',            // 1: Approved
            'bg-danger',             // 2: Denied
            'bg-secondary'           // 3: Cancelled
        ]
    }
};

function getUserTypeName(userType) {
    const userTypeNames = ['User', 'Librarian', 'Admin'];
    const typeNum = parseInt(userType);
    return userTypeNames[typeNum] || 'Unknown';
}

function getBorrowStatusName(status) {
    const statusNum = parseInt(status);
    return StatusMappings.BorrowStatus.names[statusNum] || 'Unknown';
}

function getBorrowStatusBadgeClass(status) {
    const statusNum = parseInt(status);
    return StatusMappings.BorrowStatus.badgeClasses[statusNum] || 'bg-secondary';
}

function getBorrowRequestStatusName(status) {
    const statusNum = parseInt(status);
    return StatusMappings.BorrowRequestStatus.names[statusNum] || 'Unknown';
}

function getBorrowRequestStatusBadgeClass(status) {
    const statusNum = parseInt(status);
    return StatusMappings.BorrowRequestStatus.badgeClasses[statusNum] || 'bg-secondary';
}

/**
 * Get status name prioritizing request status over borrow status
 * Used in history displays where both statuses are relevant
 * @param {number} borrowStatus - BorrowStatus enum value
 * @param {number} requestStatus - BorrowRequestStatus enum value
 * @returns {string} Status display name
 */
function getDisplayStatus(borrowStatus, requestStatus) {
    // If request was denied or cancelled, show that regardless of borrow status
    if (requestStatus === BorrowRequestStatus.Denied || requestStatus === BorrowRequestStatus.Cancelled) {
        return getBorrowRequestStatusName(requestStatus);
    }
    return getBorrowStatusName(borrowStatus);
}

/**
 * Get status badge class prioritizing request status over borrow status
 * @param {number} borrowStatus - BorrowStatus enum value
 * @param {number} requestStatus - BorrowRequestStatus enum value
 * @returns {string} Bootstrap badge class
 */
function getDisplayStatusBadgeClass(borrowStatus, requestStatus) {
    // If request was denied or cancelled, use request status styling
    if (requestStatus === BorrowRequestStatus.Denied || requestStatus === BorrowRequestStatus.Cancelled) {
        return getBorrowRequestStatusBadgeClass(requestStatus);
    }
    return getBorrowStatusBadgeClass(borrowStatus);
}

function isAuthenticated() {
    const token = localStorage.getItem('authToken');
    const userName = localStorage.getItem('userName');
    return !!(token && userName);
}

function hasRole(...roles) {
    const userType = parseInt(localStorage.getItem('userType'));
    return roles.includes(userType);
}

function getAuthData() {
    return {
        token: localStorage.getItem('authToken'),
        userName: localStorage.getItem('userName'),
        userType: parseInt(localStorage.getItem('userType'))
    };
}

// Export auth utilities
window.Auth = {
    UserType,
    BorrowStatus,
    BorrowRequestStatus,
    StatusMappings,
    getUserTypeName,
    getBorrowStatusName,
    getBorrowStatusBadgeClass,
    getBorrowRequestStatusName,
    getBorrowRequestStatusBadgeClass,
    getDisplayStatus,
    getDisplayStatusBadgeClass,
    isAuthenticated,
    hasRole,
    getAuthData
};
