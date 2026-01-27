// Theme Management
window.setTheme = function(themeClass) {
    document.body.className = themeClass;
    localStorage.setItem('theme', themeClass);
};

window.getTheme = function() {
    return localStorage.getItem('theme') || 'light-theme';
};

window.initTheme = function() {
    const theme = window.getTheme();
    document.body.className = theme;
};

// Markdown Editor Helpers
window.insertMarkdown = function(textarea, before, after) {
    const start = textarea.selectionStart;
    const end = textarea.selectionEnd;
    const text = textarea.value;
    const selectedText = text.substring(start, end);
    
    const newText = text.substring(0, start) + before + selectedText + after + text.substring(end);
    textarea.value = newText;
    
    // Set cursor position
    const newPosition = start + before.length + selectedText.length;
    textarea.setSelectionRange(newPosition, newPosition);
    textarea.focus();
    
    // Trigger change event
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
};

window.insertMarkdownById = function(elementId, before, after) {
    const textarea = document.getElementById(elementId);
    if (!textarea) {
        return;
    }

    if (typeof textarea.selectionStart !== 'number') {
        textarea.value += `${before}${after}`;
        textarea.dispatchEvent(new Event('input', { bubbles: true }));
        textarea.focus();
        return;
    }

    window.insertMarkdown(textarea, before, after);
};

// Confirm Dialog
window.confirmDialog = function(message) {
    return confirm(message);
};

// Scroll to Element
window.scrollToElement = function(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
};

// Copy to Clipboard
window.copyToClipboard = function(text) {
    navigator.clipboard.writeText(text).then(function() {
        return true;
    }, function(err) {
        console.error('Failed to copy: ', err);
        return false;
    });
};

// Download File
window.downloadFile = function(filename, content, contentType) {
    const blob = new Blob([content], { type: contentType });
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
};

// Initialize on load
document.addEventListener('DOMContentLoaded', function() {
    window.initTheme();
});
