// Handle TempData messages with SweetAlert
(function () {
    'use strict';

    // Function to show success message
    function showSuccessMessage(message) {
        if (message && message.trim() !== '') {
            Swal.fire({
                icon: 'success',
                title: 'موفق',
                text: message,
                toast: true,
                position: 'top-end',
                showConfirmButton: false,
                timer: 3000,
                timerProgressBar: true,
                showClass: {
                    popup: 'animate__animated animate__fadeInRight'
                },
                hideClass: {
                    popup: 'animate__animated animate__fadeOutRight'
                }
            });
        }
    }

    // Function to show error message
    function showErrorMessage(message) {
        if (message && message.trim() !== '') {
            Swal.fire({
                icon: 'error',
                title: 'خطا',
                text: message,
                toast: true,
                position: 'top-end',
                showConfirmButton: false,
                timer: 4000,
                timerProgressBar: true,
                showClass: {
                    popup: 'animate__animated animate__fadeInRight'
                },
                hideClass: {
                    popup: 'animate__animated animate__fadeOutRight'
                }
            });
        }
    }

    // Check for TempData messages on page load
    document.addEventListener('DOMContentLoaded', function () {
        // Get TempData values from global variables (set by Razor partial)
        if (typeof window.tempDataSuccessMessage !== 'undefined' && window.tempDataSuccessMessage) {
            showSuccessMessage(window.tempDataSuccessMessage);
            // Clear the value after showing
            window.tempDataSuccessMessage = null;
        }

        if (typeof window.tempDataErrorMessage !== 'undefined' && window.tempDataErrorMessage) {
            showErrorMessage(window.tempDataErrorMessage);
            // Clear the value after showing
            window.tempDataErrorMessage = null;
        }
    });
})();

