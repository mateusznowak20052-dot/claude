classdef NAZWISKO_DC < matlab.apps.AppBase

    % Properties that correspond to app components
    properties (Access = public)
        UIFigure            matlab.ui.Figure
        Image               matlab.ui.control.Image
        IzEditFieldLabel    matlab.ui.control.Label
        IzEditField         matlab.ui.control.NumericEditField
        I12EditFieldLabel   matlab.ui.control.Label
        I12EditField        matlab.ui.control.NumericEditField
        I34EditFieldLabel   matlab.ui.control.Label
        I34EditField        matlab.ui.control.NumericEditField
        U1EditFieldLabel    matlab.ui.control.Label
        U1EditField         matlab.ui.control.NumericEditField
        U2EditFieldLabel    matlab.ui.control.Label
        U2EditField         matlab.ui.control.NumericEditField
        U3EditFieldLabel    matlab.ui.control.Label
        U3EditField         matlab.ui.control.NumericEditField
        U4EditFieldLabel    matlab.ui.control.Label
        U4EditField         matlab.ui.control.NumericEditField
        UzSliderLabel       matlab.ui.control.Label
        UzSlider            matlab.ui.control.Slider
        UzEditField         matlab.ui.control.NumericEditField
        R1SliderLabel       matlab.ui.control.Label
        R1Slider            matlab.ui.control.Slider
        R1EditField         matlab.ui.control.NumericEditField
        R2SliderLabel       matlab.ui.control.Label
        R2Slider            matlab.ui.control.Slider
        R2EditField         matlab.ui.control.NumericEditField
        R3SliderLabel       matlab.ui.control.Label
        R3Slider            matlab.ui.control.Slider
        R3EditField         matlab.ui.control.NumericEditField
        R4SliderLabel       matlab.ui.control.Label
        R4Slider            matlab.ui.control.Slider
        R4EditField         matlab.ui.control.NumericEditField
        UminEditFieldLabel  matlab.ui.control.Label
        UminEditField       matlab.ui.control.NumericEditField
        UmaxEditFieldLabel  matlab.ui.control.Label
        UmaxEditField       matlab.ui.control.NumericEditField
        ObliczButton        matlab.ui.control.Button
        RysujButton         matlab.ui.control.Button
        ZakonczButton       matlab.ui.control.Button
        UIAxes              matlab.ui.control.UIAxes
        UIAxes2             matlab.ui.control.UIAxes
    end

    methods (Access = private)

        % Jedna funkcja obliczeniowa dla obu przyciskow.
        % Dziala dla skalara Uz i dla wektora Uz (operatory .* i ./).
        function [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4)
            R12 = R1 + R2;
            R34 = R3 + R4;
            Rz  = R12.*R34./(R12 + R34);

            Iz  = Uz./Rz;
            I12 = Uz./R12;
            I34 = Uz./R34;

            U1 = R1.*I12;
            U2 = R2.*I12;
            U3 = R3.*I34;
            U4 = R4.*I34;
        end
    end

    % Callbacks that handle component events
    methods (Access = private)

        % Button pushed function: ObliczButton
        function ObliczButtonPushed(app, event)
            Uz = app.UzSlider.Value;
            R1 = app.R1Slider.Value;
            R2 = app.R2Slider.Value;
            R3 = app.R3Slider.Value;
            R4 = app.R4Slider.Value;

            [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4);

            app.IzEditField.Value  = Iz*1000;
            app.I12EditField.Value = I12*1000;
            app.I34EditField.Value = I34*1000;

            app.U1EditField.Value = U1;
            app.U2EditField.Value = U2;
            app.U3EditField.Value = U3;
            app.U4EditField.Value = U4;
        end

        % Button pushed function: RysujButton
        function RysujButtonPushed(app, event)
            Umin = app.UminEditField.Value;
            Umax = app.UmaxEditField.Value;

            if ~(isfinite(Umin) && isfinite(Umax) && Umin >= 0 && Umin < Umax && Umax <= 30)
                uialert(app.UIFigure, 'Bledny zakres. Wymagane: 0 <= Umin < Umax <= 30 V.', 'Blad zakresu');
                return
            end

            R1 = app.R1Slider.Value;
            R2 = app.R2Slider.Value;
            R3 = app.R3Slider.Value;
            R4 = app.R4Slider.Value;

            Uz = linspace(Umin, Umax, 101);
            [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4);

            % Wykres pradow [mA]
            plot(app.UIAxes, Uz, Iz*1000, '-', 'LineWidth', 2);
            hold(app.UIAxes, 'on');
            plot(app.UIAxes, Uz, I12*1000, '--', 'LineWidth', 3);
            plot(app.UIAxes, Uz, I34*1000, ':', 'LineWidth', 2);
            hold(app.UIAxes, 'off');
            xlim(app.UIAxes, [Umin Umax]);
            grid(app.UIAxes, 'on');
            title(app.UIAxes, 'Prady');
            xlabel(app.UIAxes, 'U_z [V]');
            ylabel(app.UIAxes, 'I [mA]');
            legend(app.UIAxes, 'I_z', 'I_{12}', 'I_{34}', 'Location', 'northwest');

            % Wykres spadkow napiec [V]
            plot(app.UIAxes2, Uz, U1, '-', 'LineWidth', 2);
            hold(app.UIAxes2, 'on');
            plot(app.UIAxes2, Uz, U2, '--', 'LineWidth', 2);
            plot(app.UIAxes2, Uz, U3, ':', 'LineWidth', 2);
            plot(app.UIAxes2, Uz, U4, '-.', 'LineWidth', 2);
            hold(app.UIAxes2, 'off');
            xlim(app.UIAxes2, [Umin Umax]);
            grid(app.UIAxes2, 'on');
            title(app.UIAxes2, 'Spadki napiec');
            xlabel(app.UIAxes2, 'U_z [V]');
            ylabel(app.UIAxes2, 'U [V]');
            legend(app.UIAxes2, 'U_1', 'U_2', 'U_3', 'U_4', 'Location', 'northwest');
        end

        % Value changed function: UzSlider
        function UzSliderValueChanged(app, event)
            value = app.UzSlider.Value;
            app.UzEditField.Value = value;
        end

        % Value changed function: R1Slider
        function R1SliderValueChanged(app, event)
            value = app.R1Slider.Value;
            app.R1EditField.Value = value;
        end

        % Value changed function: R2Slider
        function R2SliderValueChanged(app, event)
            value = app.R2Slider.Value;
            app.R2EditField.Value = value;
        end

        % Value changed function: R3Slider
        function R3SliderValueChanged(app, event)
            value = app.R3Slider.Value;
            app.R3EditField.Value = value;
        end

        % Value changed function: R4Slider
        function R4SliderValueChanged(app, event)
            value = app.R4Slider.Value;
            app.R4EditField.Value = value;
        end

        % Value changed function: UzEditField
        function UzEditFieldValueChanged(app, event)
            value = app.UzEditField.Value;
            app.UzSlider.Value = value;
        end

        % Value changed function: R1EditField
        function R1EditFieldValueChanged(app, event)
            value = app.R1EditField.Value;
            app.R1Slider.Value = value;
        end

        % Value changed function: R2EditField
        function R2EditFieldValueChanged(app, event)
            value = app.R2EditField.Value;
            app.R2Slider.Value = value;
        end

        % Value changed function: R3EditField
        function R3EditFieldValueChanged(app, event)
            value = app.R3EditField.Value;
            app.R3Slider.Value = value;
        end

        % Value changed function: R4EditField
        function R4EditFieldValueChanged(app, event)
            value = app.R4EditField.Value;
            app.R4Slider.Value = value;
        end

        % Button pushed function: ZakonczButton
        function ZakonczButtonPushed(app, event)
            delete(app);
        end
    end

    % Component initialization
    methods (Access = private)

        % Create UIFigure and components
        function createComponents(app)

            % Get the file path for locating images
            pathToMLAPP = fileparts(mfilename('fullpath'));

            % Create UIFigure and hide until all components are created
            app.UIFigure = uifigure('Visible', 'off');
            app.UIFigure.Position = [100 100 1200 740];
            app.UIFigure.Name = 'Charakterystyki obwodu DC';

            % Create Image
            app.Image = uiimage(app.UIFigure);
            app.Image.Position = [20 500 640 194];
            app.Image.ImageSource = fullfile(pathToMLAPP, 'schemat.png');

            % Create IzEditFieldLabel
            app.IzEditFieldLabel = uilabel(app.UIFigure);
            app.IzEditFieldLabel.HorizontalAlignment = 'right';
            app.IzEditFieldLabel.Position = [85 700 60 22];
            app.IzEditFieldLabel.Text = 'Iz [mA]';

            % Create IzEditField
            app.IzEditField = uieditfield(app.UIFigure, 'numeric');
            app.IzEditField.ValueDisplayFormat = '%.3f';
            app.IzEditField.Editable = 'off';
            app.IzEditField.Position = [150 700 70 22];

            % Create I12EditFieldLabel
            app.I12EditFieldLabel = uilabel(app.UIFigure);
            app.I12EditFieldLabel.HorizontalAlignment = 'right';
            app.I12EditFieldLabel.Position = [225 700 65 22];
            app.I12EditFieldLabel.Text = 'I12 [mA]';

            % Create I12EditField
            app.I12EditField = uieditfield(app.UIFigure, 'numeric');
            app.I12EditField.ValueDisplayFormat = '%.3f';
            app.I12EditField.Editable = 'off';
            app.I12EditField.Position = [295 700 70 22];

            % Create I34EditFieldLabel
            app.I34EditFieldLabel = uilabel(app.UIFigure);
            app.I34EditFieldLabel.HorizontalAlignment = 'right';
            app.I34EditFieldLabel.Position = [225 545 65 22];
            app.I34EditFieldLabel.Text = 'I34 [mA]';

            % Create I34EditField
            app.I34EditField = uieditfield(app.UIFigure, 'numeric');
            app.I34EditField.ValueDisplayFormat = '%.3f';
            app.I34EditField.Editable = 'off';
            app.I34EditField.Position = [295 545 70 22];

            % Create U1EditFieldLabel
            app.U1EditFieldLabel = uilabel(app.UIFigure);
            app.U1EditFieldLabel.HorizontalAlignment = 'right';
            app.U1EditFieldLabel.Position = [365 625 40 22];
            app.U1EditFieldLabel.Text = 'U1 [V]';

            % Create U1EditField
            app.U1EditField = uieditfield(app.UIFigure, 'numeric');
            app.U1EditField.ValueDisplayFormat = '%.3f';
            app.U1EditField.Editable = 'off';
            app.U1EditField.Position = [408 625 60 22];

            % Create U2EditFieldLabel
            app.U2EditFieldLabel = uilabel(app.UIFigure);
            app.U2EditFieldLabel.HorizontalAlignment = 'right';
            app.U2EditFieldLabel.Position = [490 625 40 22];
            app.U2EditFieldLabel.Text = 'U2 [V]';

            % Create U2EditField
            app.U2EditField = uieditfield(app.UIFigure, 'numeric');
            app.U2EditField.ValueDisplayFormat = '%.3f';
            app.U2EditField.Editable = 'off';
            app.U2EditField.Position = [533 625 60 22];

            % Create U3EditFieldLabel
            app.U3EditFieldLabel = uilabel(app.UIFigure);
            app.U3EditFieldLabel.HorizontalAlignment = 'right';
            app.U3EditFieldLabel.Position = [365 535 40 22];
            app.U3EditFieldLabel.Text = 'U3 [V]';

            % Create U3EditField
            app.U3EditField = uieditfield(app.UIFigure, 'numeric');
            app.U3EditField.ValueDisplayFormat = '%.3f';
            app.U3EditField.Editable = 'off';
            app.U3EditField.Position = [408 535 60 22];

            % Create U4EditFieldLabel
            app.U4EditFieldLabel = uilabel(app.UIFigure);
            app.U4EditFieldLabel.HorizontalAlignment = 'right';
            app.U4EditFieldLabel.Position = [490 535 40 22];
            app.U4EditFieldLabel.Text = 'U4 [V]';

            % Create U4EditField
            app.U4EditField = uieditfield(app.UIFigure, 'numeric');
            app.U4EditField.ValueDisplayFormat = '%.3f';
            app.U4EditField.Editable = 'off';
            app.U4EditField.Position = [533 535 60 22];

            % Create UzSliderLabel
            app.UzSliderLabel = uilabel(app.UIFigure);
            app.UzSliderLabel.HorizontalAlignment = 'right';
            app.UzSliderLabel.Position = [20 450 60 22];
            app.UzSliderLabel.Text = 'Uz [V]';

            % Create UzSlider
            app.UzSlider = uislider(app.UIFigure);
            app.UzSlider.Limits = [0 30];
            app.UzSlider.ValueChangedFcn = createCallbackFcn(app, @UzSliderValueChanged, true);
            app.UzSlider.Position = [100 459 380 3];
            app.UzSlider.Value = 12;

            % Create UzEditField
            app.UzEditField = uieditfield(app.UIFigure, 'numeric');
            app.UzEditField.Limits = [0 30];
            app.UzEditField.ValueChangedFcn = createCallbackFcn(app, @UzEditFieldValueChanged, true);
            app.UzEditField.Position = [510 450 80 22];
            app.UzEditField.Value = 12;

            % Create R1SliderLabel
            app.R1SliderLabel = uilabel(app.UIFigure);
            app.R1SliderLabel.HorizontalAlignment = 'right';
            app.R1SliderLabel.Position = [20 390 60 22];
            app.R1SliderLabel.Text = 'R1 [Ω]';

            % Create R1Slider
            app.R1Slider = uislider(app.UIFigure);
            app.R1Slider.Limits = [1 1000];
            app.R1Slider.ValueChangedFcn = createCallbackFcn(app, @R1SliderValueChanged, true);
            app.R1Slider.Position = [100 399 380 3];
            app.R1Slider.Value = 100;

            % Create R1EditField
            app.R1EditField = uieditfield(app.UIFigure, 'numeric');
            app.R1EditField.Limits = [1 1000];
            app.R1EditField.ValueChangedFcn = createCallbackFcn(app, @R1EditFieldValueChanged, true);
            app.R1EditField.Position = [510 390 80 22];
            app.R1EditField.Value = 100;

            % Create R2SliderLabel
            app.R2SliderLabel = uilabel(app.UIFigure);
            app.R2SliderLabel.HorizontalAlignment = 'right';
            app.R2SliderLabel.Position = [20 330 60 22];
            app.R2SliderLabel.Text = 'R2 [Ω]';

            % Create R2Slider
            app.R2Slider = uislider(app.UIFigure);
            app.R2Slider.Limits = [1 1000];
            app.R2Slider.ValueChangedFcn = createCallbackFcn(app, @R2SliderValueChanged, true);
            app.R2Slider.Position = [100 339 380 3];
            app.R2Slider.Value = 200;

            % Create R2EditField
            app.R2EditField = uieditfield(app.UIFigure, 'numeric');
            app.R2EditField.Limits = [1 1000];
            app.R2EditField.ValueChangedFcn = createCallbackFcn(app, @R2EditFieldValueChanged, true);
            app.R2EditField.Position = [510 330 80 22];
            app.R2EditField.Value = 200;

            % Create R3SliderLabel
            app.R3SliderLabel = uilabel(app.UIFigure);
            app.R3SliderLabel.HorizontalAlignment = 'right';
            app.R3SliderLabel.Position = [20 270 60 22];
            app.R3SliderLabel.Text = 'R3 [Ω]';

            % Create R3Slider
            app.R3Slider = uislider(app.UIFigure);
            app.R3Slider.Limits = [1 1000];
            app.R3Slider.ValueChangedFcn = createCallbackFcn(app, @R3SliderValueChanged, true);
            app.R3Slider.Position = [100 279 380 3];
            app.R3Slider.Value = 150;

            % Create R3EditField
            app.R3EditField = uieditfield(app.UIFigure, 'numeric');
            app.R3EditField.Limits = [1 1000];
            app.R3EditField.ValueChangedFcn = createCallbackFcn(app, @R3EditFieldValueChanged, true);
            app.R3EditField.Position = [510 270 80 22];
            app.R3EditField.Value = 150;

            % Create R4SliderLabel
            app.R4SliderLabel = uilabel(app.UIFigure);
            app.R4SliderLabel.HorizontalAlignment = 'right';
            app.R4SliderLabel.Position = [20 210 60 22];
            app.R4SliderLabel.Text = 'R4 [Ω]';

            % Create R4Slider
            app.R4Slider = uislider(app.UIFigure);
            app.R4Slider.Limits = [1 1000];
            app.R4Slider.ValueChangedFcn = createCallbackFcn(app, @R4SliderValueChanged, true);
            app.R4Slider.Position = [100 219 380 3];
            app.R4Slider.Value = 450;

            % Create R4EditField
            app.R4EditField = uieditfield(app.UIFigure, 'numeric');
            app.R4EditField.Limits = [1 1000];
            app.R4EditField.ValueChangedFcn = createCallbackFcn(app, @R4EditFieldValueChanged, true);
            app.R4EditField.Position = [510 210 80 22];
            app.R4EditField.Value = 450;

            % Create UminEditFieldLabel
            app.UminEditFieldLabel = uilabel(app.UIFigure);
            app.UminEditFieldLabel.HorizontalAlignment = 'right';
            app.UminEditFieldLabel.Position = [20 150 60 22];
            app.UminEditFieldLabel.Text = 'Umin [V]';

            % Create UminEditField
            app.UminEditField = uieditfield(app.UIFigure, 'numeric');
            app.UminEditField.Position = [90 150 80 22];
            app.UminEditField.Value = 0;

            % Create UmaxEditFieldLabel
            app.UmaxEditFieldLabel = uilabel(app.UIFigure);
            app.UmaxEditFieldLabel.HorizontalAlignment = 'right';
            app.UmaxEditFieldLabel.Position = [190 150 60 22];
            app.UmaxEditFieldLabel.Text = 'Umax [V]';

            % Create UmaxEditField
            app.UmaxEditField = uieditfield(app.UIFigure, 'numeric');
            app.UmaxEditField.Position = [260 150 80 22];
            app.UmaxEditField.Value = 24;

            % Create ObliczButton
            app.ObliczButton = uibutton(app.UIFigure, 'push');
            app.ObliczButton.ButtonPushedFcn = createCallbackFcn(app, @ObliczButtonPushed, true);
            app.ObliczButton.Position = [20 70 130 40];
            app.ObliczButton.Text = 'Oblicz';

            % Create RysujButton
            app.RysujButton = uibutton(app.UIFigure, 'push');
            app.RysujButton.ButtonPushedFcn = createCallbackFcn(app, @RysujButtonPushed, true);
            app.RysujButton.Position = [170 70 130 40];
            app.RysujButton.Text = 'Rysuj';

            % Create ZakonczButton
            app.ZakonczButton = uibutton(app.UIFigure, 'push');
            app.ZakonczButton.ButtonPushedFcn = createCallbackFcn(app, @ZakonczButtonPushed, true);
            app.ZakonczButton.Position = [320 70 130 40];
            app.ZakonczButton.Text = 'Zakoncz';

            % Create UIAxes
            app.UIAxes = uiaxes(app.UIFigure);
            title(app.UIAxes, 'Prady')
            xlabel(app.UIAxes, 'U_z [V]')
            ylabel(app.UIAxes, 'I [mA]')
            app.UIAxes.Position = [690 385 490 335];

            % Create UIAxes2
            app.UIAxes2 = uiaxes(app.UIFigure);
            title(app.UIAxes2, 'Spadki napiec')
            xlabel(app.UIAxes2, 'U_z [V]')
            ylabel(app.UIAxes2, 'U [V]')
            app.UIAxes2.Position = [690 30 490 335];

            % Show the figure after all components are created
            app.UIFigure.Visible = 'on';
        end
    end

    % App creation and deletion
    methods (Access = public)

        % Construct app
        function app = NAZWISKO_DC

            % Create UIFigure and components
            createComponents(app)

            % Register the app with App Designer
            registerApp(app, app.UIFigure)

            if nargout == 0
                clear app
            end
        end

        % Code that executes before app deletion
        function delete(app)

            % Delete UIFigure when app is deleted
            delete(app.UIFigure)
        end
    end
end
