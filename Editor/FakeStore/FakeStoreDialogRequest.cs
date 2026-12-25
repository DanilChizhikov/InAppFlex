using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace DTech.InAppFlex.Editor
{
    internal sealed class FakeStoreDialogRequest
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        // Unity IAP exposes no public replacement UI for its built-in Fake Store.
        internal static readonly Type NativeWindowType =
            Type.GetType("UnityEngine.Purchasing.UIFakeStoreWindow, Unity.Purchasing.Stores");

        private readonly Action _approve;
        private readonly Action _cancel;
        private readonly Action<int> _select;

        internal Behaviour Source { get; }
        internal string Query { get; }
        internal string ApproveText { get; }
        internal string CancelText { get; }
        internal List<string> Options { get; }
        internal int SelectedOption { get; }
        internal bool CanCancel => _cancel != null;

        private FakeStoreDialogRequest(Behaviour source, string query, string approveText, string cancelText,
                                       Action approve, Action cancel, Action<int> select, List<string> options,
                                       int selectedOption)
        {
            Source = source;
            Query = query;
            ApproveText = approveText;
            CancelText = cancelText;
            _approve = approve;
            _cancel = cancel;
            _select = select;
            Options = options;
            SelectedOption = selectedOption;
        }

        internal static bool TryCreate(Behaviour source, out FakeStoreDialogRequest request)
        {
            request = null;
            if (source == null || source.GetType() != NativeWindowType || !source.enabled)
            {
                return false;
            }

            try
            {
                string query = Read<string>(source, "m_QueryText");
                string approveText = Read<string>(source, "m_OkText");
                string cancelText = Read<string>(source, "m_CancelText");
                Action approve = Read<Action>(source, "m_OnOk");
                Action cancel = Read<Action>(source, "m_OnCancel");
                Action<int> select = Read<Action<int>>(source, "m_OnDropdown");
                if (string.IsNullOrEmpty(query) || string.IsNullOrEmpty(approveText) || approve == null ||
                    (cancel == null && select == null))
                {
                    return false;
                }

                List<string> options = null;
                int selectedOption = 0;
                if (select != null)
                {
                    var dropdown = Read<object>(source, "m_Dropdown");
                    List<string> nativeOptions = Read<List<string>>(dropdown, "m_Options");
                    if (nativeOptions == null || nativeOptions.Count == 0)
                    {
                        return false;
                    }

                    options = new List<string>(nativeOptions);
                    string selectedText = Read<string>(source, "m_LastSelectedOptionText");
                    selectedOption = Mathf.Max(0, options.IndexOf(selectedText));
                }

                request = new FakeStoreDialogRequest(source, query, approveText, cancelText,
                    approve, cancel, select, options, selectedOption);
                return true;
            }
            catch (Exception)
            {
                // A different IAP implementation must keep its own dialog.
                return false;
            }
        }

        internal void Suppress()
        {
            if (Source != null)
            {
                Source.enabled = false;
            }
        }

        internal void Restore()
        {
            if (Source != null)
            {
                Source.enabled = true;
            }
        }

        internal void Respond(bool approve, int selectedOption)
        {
            if (Source == null)
            {
                return;
            }

            if (approve)
            {
                if (_select != null)
                {
                    _select(selectedOption);
                }

                _approve();
            }
            else
            {
                _cancel?.Invoke();
            }
        }

        private static T Read<T>(object target, string name)
        {
            FieldInfo field = target?.GetType().GetField(name, Fields);
            if (field == null)
            {
                throw new MissingFieldException(target?.GetType().FullName, name);
            }

            return (T)field.GetValue(target);
        }
    }
}
