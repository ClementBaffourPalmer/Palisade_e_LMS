// Site-wide JavaScript functionality

// Initialize tooltips
document.addEventListener('DOMContentLoaded', function() {
    // Initialize Bootstrap tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });

    // Auto-dismiss alerts after 5 seconds
    setTimeout(function() {
        var alerts = document.querySelectorAll('.alert-dismissible');
        alerts.forEach(function(alert) {
            var bsAlert = new bootstrap.Alert(alert);
            bsAlert.close();
        });
    }, 5000);

    // Add loading states to buttons
    addLoadingStates();
    
    // Initialize file upload enhancements
    initializeFileUploads();
    
    // Add confirmation dialogs
    addConfirmationDialogs();
});

// Add loading states to form submissions
function addLoadingStates() {
    const forms = document.querySelectorAll('form');
    forms.forEach(form => {
        form.addEventListener('submit', function() {
            const submitBtn = form.querySelector('button[type="submit"]');
            if (submitBtn && !submitBtn.disabled) {
                const originalText = submitBtn.innerHTML;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Loading...';
                submitBtn.disabled = true;
                
                // Re-enable after 10 seconds as fallback
                setTimeout(() => {
                    submitBtn.innerHTML = originalText;
                    submitBtn.disabled = false;
                }, 10000);
            }
        });
    });
}

// Enhanced file upload functionality
function initializeFileUploads() {
    const fileInputs = document.querySelectorAll('input[type="file"]');
    
    fileInputs.forEach(input => {
        input.addEventListener('change', function(e) {
            const file = e.target.files[0];
            if (file) {
                // Display file info
                displayFileInfo(input, file);
                
                // Validate file size (50MB limit)
                if (file.size > 50 * 1024 * 1024) {
                    showAlert('File size must be less than 50MB', 'danger');
                    input.value = '';
                    return;
                }
                
                // Validate file type
                const allowedTypes = [
                    'application/pdf',
                    'application/msword',
                    'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
                    'application/vnd.ms-powerpoint',
                    'application/vnd.openxmlformats-officedocument.presentationml.presentation',
                    'application/vnd.ms-excel',
                    'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
                    'text/plain',
                    'video/mp4',
                    'video/avi',
                    'video/quicktime',
                    'image/jpeg',
                    'image/png',
                    'image/gif'
                ];
                
                if (!allowedTypes.includes(file.type)) {
                    showAlert('File type not supported. Please upload a valid document, image, or video file.', 'warning');
                }
            }
        });
    });
}

// Display file information
function displayFileInfo(input, file) {
    const fileSize = (file.size / 1024 / 1024).toFixed(2);
    const fileInfo = document.createElement('div');
    fileInfo.className = 'mt-2 text-muted small';
    fileInfo.innerHTML = `
        <i class="fas fa-file me-1"></i>
        ${file.name} (${fileSize} MB)
    `;
    
    // Remove existing file info
    const existingInfo = input.parentNode.querySelector('.file-info');
    if (existingInfo) {
        existingInfo.remove();
    }
    
    fileInfo.className += ' file-info';
    input.parentNode.appendChild(fileInfo);
}

// Add confirmation dialogs for dangerous actions
function addConfirmationDialogs() {
    const dangerousForms = document.querySelectorAll('form[onsubmit*="confirm"]');
    dangerousForms.forEach(form => {
        form.addEventListener('submit', function(e) {
            const confirmMessage = form.getAttribute('onsubmit').match(/confirm\('([^']+)'\)/);
            if (confirmMessage && !confirm(confirmMessage[1])) {
                e.preventDefault();
                return false;
            }
        });
    });
}

// Show alert messages
function showAlert(message, type = 'info') {
    const alertContainer = document.createElement('div');
    alertContainer.className = `alert alert-${type} alert-dismissible fade show`;
    alertContainer.innerHTML = `
        ${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    
    // Insert at the top of main content
    const main = document.querySelector('main');
    if (main) {
        main.insertBefore(alertContainer, main.firstChild);
        
        // Auto-dismiss after 5 seconds
        setTimeout(() => {
            const bsAlert = new bootstrap.Alert(alertContainer);
            bsAlert.close();
        }, 5000);
    }
}

// Quiz-specific functionality
class QuizManager {
    constructor(timeLimit) {
        this.timeLimit = timeLimit * 60; // Convert to seconds
        this.timeRemaining = this.timeLimit;
        this.timerInterval = null;
        this.warningShown = false;
        
        this.initializeTimer();
        this.initializeProgressTracking();
        this.initializeAutoSave();
    }
    
    initializeTimer() {
        this.updateTimerDisplay();
        this.timerInterval = setInterval(() => {
            this.timeRemaining--;
            this.updateTimerDisplay();
            
            // Show warning at 5 minutes
            if (this.timeRemaining === 300 && !this.warningShown) {
                this.showTimeWarning();
                this.warningShown = true;
            }
            
            // Auto-submit when time is up
            if (this.timeRemaining <= 0) {
                this.autoSubmit();
            }
        }, 1000);
    }
    
    updateTimerDisplay() {
        const minutes = Math.floor(this.timeRemaining / 60);
        const seconds = this.timeRemaining % 60;
        const display = `${minutes}:${seconds.toString().padStart(2, '0')}`;
        
        const timerElement = document.getElementById('time-remaining');
        if (timerElement) {
            timerElement.textContent = display;
            
            // Change color when time is running low
            const timerBadge = document.getElementById('timer');
            if (this.timeRemaining <= 300) { // 5 minutes
                timerBadge.className = 'badge bg-danger fs-6';
            } else if (this.timeRemaining <= 600) { // 10 minutes
                timerBadge.className = 'badge bg-warning fs-6';
            }
        }
    }
    
    showTimeWarning() {
        showAlert('⚠️ Only 5 minutes remaining!', 'warning');
    }
    
    autoSubmit() {
        clearInterval(this.timerInterval);
        showAlert('Time is up! Submitting quiz automatically...', 'info');
        
        setTimeout(() => {
            const form = document.getElementById('quizForm');
            if (form) {
                form.submit();
            }
        }, 2000);
    }
    
    initializeProgressTracking() {
        const inputs = document.querySelectorAll('input[type="radio"], textarea');
        inputs.forEach(input => {
            input.addEventListener('change', () => this.updateProgress());
            input.addEventListener('input', () => this.updateProgress());
        });
        
        this.updateProgress();
    }
    
    updateProgress() {
        const totalQuestions = document.querySelectorAll('.card .card-body h6').length;
        const answeredQuestions = this.getAnsweredQuestionCount();
        
        const progressElement = document.getElementById('answered-count');
        const progressBar = document.getElementById('progress-bar');
        
        if (progressElement) {
            progressElement.textContent = answeredQuestions;
        }
        
        if (progressBar) {
            const percentage = (answeredQuestions / totalQuestions) * 100;
            progressBar.style.width = percentage + '%';
            
            if (percentage === 100) {
                progressBar.className = 'progress-bar bg-success';
            } else if (percentage >= 50) {
                progressBar.className = 'progress-bar bg-warning';
            } else {
                progressBar.className = 'progress-bar';
            }
        }
    }
    
    getAnsweredQuestionCount() {
        const radioGroups = {};
        const radios = document.querySelectorAll('input[type="radio"]:checked');
        radios.forEach(radio => {
            radioGroups[radio.name] = true;
        });
        
        const textareas = document.querySelectorAll('textarea');
        let textAnswers = 0;
        textareas.forEach(textarea => {
            if (textarea.value.trim()) {
                textAnswers++;
            }
        });
        
        return Object.keys(radioGroups).length + textAnswers;
    }
    
    initializeAutoSave() {
        // Save answers to localStorage every 30 seconds
        setInterval(() => {
            this.saveAnswersToStorage();
        }, 30000);
        
        // Load saved answers on page load
        this.loadAnswersFromStorage();
    }
    
    saveAnswersToStorage() {
        const answers = {};
        
        // Save radio button answers
        const radios = document.querySelectorAll('input[type="radio"]:checked');
        radios.forEach(radio => {
            answers[radio.name] = radio.value;
        });
        
        // Save textarea answers
        const textareas = document.querySelectorAll('textarea');
        textareas.forEach(textarea => {
            if (textarea.name && textarea.value.trim()) {
                answers[textarea.name] = textarea.value;
            }
        });
        
        const quizId = document.querySelector('input[name="quizId"]')?.value;
        if (quizId) {
            localStorage.setItem(`quiz_${quizId}_answers`, JSON.stringify(answers));
        }
    }
    
    loadAnswersFromStorage() {
        const quizId = document.querySelector('input[name="quizId"]')?.value;
        if (!quizId) return;
        
        const savedAnswers = localStorage.getItem(`quiz_${quizId}_answers`);
        if (!savedAnswers) return;
        
        try {
            const answers = JSON.parse(savedAnswers);
            
            // Restore radio button answers
            Object.keys(answers).forEach(name => {
                const input = document.querySelector(`input[name="${name}"][value="${answers[name]}"]`);
                if (input && input.type === 'radio') {
                    input.checked = true;
                }
                
                // Restore textarea answers
                const textarea = document.querySelector(`textarea[name="${name}"]`);
                if (textarea) {
                    textarea.value = answers[name];
                }
            });
            
            this.updateProgress();
        } catch (e) {
            console.error('Error loading saved answers:', e);
        }
    }
    
    clearSavedAnswers() {
        const quizId = document.querySelector('input[name="quizId"]')?.value;
        if (quizId) {
            localStorage.removeItem(`quiz_${quizId}_answers`);
        }
    }
}

// Initialize quiz manager if on quiz page
document.addEventListener('DOMContentLoaded', function() {
    const quizForm = document.getElementById('quizForm');
    if (quizForm) {
        const timeLimitElement = document.querySelector('[data-time-limit]');
        if (timeLimitElement) {
            const timeLimit = parseInt(timeLimitElement.dataset.timeLimit);
            window.quizManager = new QuizManager(timeLimit);
            
            // Clear saved answers on successful submission
            quizForm.addEventListener('submit', function() {
                setTimeout(() => {
                    window.quizManager.clearSavedAnswers();
                }, 1000);
            });
        }
    }
});

// Prevent accidental page navigation during quiz
window.addEventListener('beforeunload', function(e) {
    const quizForm = document.getElementById('quizForm');
    if (quizForm && !quizForm.dataset.submitted) {
        e.preventDefault();
        e.returnValue = 'You have an active quiz. Are you sure you want to leave?';
        return e.returnValue;
    }
});

// Mark form as submitted to prevent beforeunload warning
document.addEventListener('DOMContentLoaded', function() {
    const quizForm = document.getElementById('quizForm');
    if (quizForm) {
        quizForm.addEventListener('submit', function() {
            quizForm.dataset.submitted = 'true';
        });
    }
});

// Smooth scrolling for anchor links
document.querySelectorAll('a[href^="#"]').forEach(anchor => {
    anchor.addEventListener('click', function (e) {
        e.preventDefault();
        const target = document.querySelector(this.getAttribute('href'));
        if (target) {
            target.scrollIntoView({
                behavior: 'smooth',
                block: 'start'
            });
        }
    });
});

// Add fade-in animation to cards
document.addEventListener('DOMContentLoaded', function() {
    const cards = document.querySelectorAll('.card');
    cards.forEach((card, index) => {
        card.style.animationDelay = `${index * 0.1}s`;
        card.classList.add('fade-in');
    });
});
