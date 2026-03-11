using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using log4net.Appender;
using log4net.Core;
using log4net.Layout;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ProtocolsTool
{
    internal class LogToGUI : AppenderSkeleton
    {
        TextBox _textBox;
        private readonly Dispatcher _uiDispatcher;

        public LogToGUI(TextBox textBox)
        {
            _textBox = textBox;
            _uiDispatcher = App.Current.Dispatcher;
        }

        protected override void Append(LoggingEvent loggingEvent)
        {
            if (_textBox is null)
            {
                return;
            }

            var patternLayout = this.Layout as PatternLayout;

            string strMessage = default;
            if (patternLayout != null)
            {
                strMessage = patternLayout.Format(loggingEvent);

                if (loggingEvent.ExceptionObject != null)
                {
                    strMessage += loggingEvent.ExceptionObject.ToString() + Environment.NewLine;
                }
            }
            else
            {
                strMessage = loggingEvent.LoggerName + "-" + loggingEvent.RenderedMessage + Environment.NewLine;
            }

            if (_uiDispatcher.CheckAccess())
            {
                AppendMsg(strMessage);
            }
            else
            {
                 _uiDispatcher.InvokeAsync(() =>
                {
                    AppendMsg(strMessage);
                }).Wait();
            }
        }

        public void AppendMsg(string strMessage)
        {
            _textBox.Text += strMessage;
            if (_textBox.Text.Length > 20000)
            {
                _textBox.Text.Remove(0, 20000);
            }
            _textBox.ScrollToEnd();
        }
    }
}
