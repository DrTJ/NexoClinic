// API Error Handler Utility
// Provides detailed error display for API calls

(function () {
    'use strict';

    /**
     * Handles API errors and displays detailed error information
     * @param {Response} response - The fetch response object
     * @param {Object} options - Options for error handling
     * @returns {Promise} - Promise that resolves with error details
     */
    async function handleApiError(response, options = {}) {
        const {
            showDetails = true,
            showStackTrace = false,
            customMessage = null
        } = options;

        let errorData = null;
        let errorMessage = customMessage || 'خطا در انجام درخواست';

        try {
            const contentType = response.headers.get('content-type');
            if (contentType && contentType.includes('application/json')) {
                errorData = await response.json();
                
                if (errorData.message) {
                    errorMessage = errorData.message;
                } else if (errorData.error) {
                    errorMessage = errorData.error;
                }
            } else {
                const text = await response.text();
                if (text) {
                    errorMessage = text;
                }
            }
        } catch (e) {
            console.error('Error parsing error response:', e);
        }

        // Build detailed error message
        let detailedMessage = errorMessage;
        let errorDetails = [];

        if (errorData) {
            if (errorData.errors && Array.isArray(errorData.errors) && errorData.errors.length > 0) {
                errorDetails = errorData.errors;
                if (showDetails) {
                    detailedMessage += '\n\nخطاها:\n' + errorData.errors.join('\n');
                }
            }

            if (errorData.stackTrace && showStackTrace) {
                errorDetails.push('Stack Trace: ' + errorData.stackTrace);
            }

            if (errorData.requestId) {
                errorDetails.push('Request ID: ' + errorData.requestId);
            }
        }

        // Show error using SweetAlert with details
        if (typeof Swal !== 'undefined') {
            const errorHtml = buildErrorHtml(errorMessage, errorDetails, showDetails);
            
            Swal.fire({
                icon: 'error',
                title: 'خطا',
                html: errorHtml,
                width: '600px',
                confirmButtonText: 'بستن',
                customClass: {
                    popup: 'text-right'
                }
            });
        } else if (typeof toastr !== 'undefined') {
            // Fallback to toastr if SweetAlert is not available
            toastr.error(errorMessage);
            if (errorDetails.length > 0 && showDetails) {
                console.error('Error details:', errorDetails);
            }
        } else {
            // Final fallback to alert
            alert(errorMessage);
            if (errorDetails.length > 0 && showDetails) {
                console.error('Error details:', errorDetails);
            }
        }

        return {
            message: errorMessage,
            details: errorDetails,
            data: errorData,
            status: response.status,
            statusText: response.statusText
        };
    }

    /**
     * Builds HTML for error display
     */
    function buildErrorHtml(message, details, showDetails) {
        let html = '<div class="text-right">';
        html += '<p class="mb-3"><strong>' + escapeHtml(message) + '</strong></p>';
        
        if (showDetails && details.length > 0) {
            html += '<div class="mt-3">';
            html += '<details class="text-right">';
            html += '<summary style="cursor: pointer; color: #721c24; font-weight: bold;">جزئیات خطا</summary>';
            html += '<div class="mt-2 p-2 bg-light rounded" style="max-height: 300px; overflow-y: auto; font-size: 12px;">';
            
            details.forEach(detail => {
                html += '<div class="mb-1">' + escapeHtml(detail) + '</div>';
            });
            
            html += '</div>';
            html += '</details>';
            html += '</div>';
        }
        
        html += '</div>';
        return html;
    }

    /**
     * Escapes HTML to prevent XSS
     */
    function escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    /**
     * Wrapper for fetch that automatically handles errors
     * @param {string} url - The URL to fetch
     * @param {Object} options - Fetch options
     * @param {Object} errorOptions - Error handling options
     * @returns {Promise} - Promise that resolves with the response data
     */
    async function fetchWithErrorHandling(url, options = {}, errorOptions = {}) {
        try {
            const response = await fetch(url, options);

            if (!response.ok) {
                await handleApiError(response, errorOptions);
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const contentType = response.headers.get('content-type');
            if (contentType && contentType.includes('application/json')) {
                const data = await response.json();
                
                // Check if the API response indicates an error
                if (data.success === false) {
                    await handleApiError(response, {
                        ...errorOptions,
                        customMessage: data.message || 'خطا در انجام درخواست'
                    });
                    throw new Error(data.message || 'خطا در انجام درخواست');
                }
                
                return data;
            }

            return await response.text();
        } catch (error) {
            if (error.message && !error.message.includes('HTTP error')) {
                // Network error or other non-HTTP errors
                if (typeof Swal !== 'undefined') {
                    Swal.fire({
                        icon: 'error',
                        title: 'خطا',
                        text: 'خطا در اتصال به سرور. لطفاً اتصال اینترنت خود را بررسی کنید.',
                        confirmButtonText: 'بستن'
                    });
                } else {
                    alert('خطا در اتصال به سرور: ' + error.message);
                }
            }
            throw error;
        }
    }

    // Export functions to global scope
    window.ApiErrorHandler = {
        handleApiError: handleApiError,
        fetchWithErrorHandling: fetchWithErrorHandling
    };

    // Auto-handle unhandled promise rejections from fetch calls
    window.addEventListener('unhandledrejection', function(event) {
        if (event.reason && event.reason.response) {
            handleApiError(event.reason.response, { showDetails: true });
            event.preventDefault();
        }
    });

})();



